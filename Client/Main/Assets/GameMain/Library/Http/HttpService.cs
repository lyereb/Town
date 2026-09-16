using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Dragon.Library
{
    /// <summary>
    /// 通用 HTTP API 响应包装（{ code, msg, data }）。
    /// </summary>
    public class HttpApiResponse<T>
    {
        [JsonProperty("code")]
        public int Code;

        [JsonProperty("msg")]
        public string Message;

        [JsonProperty("data")]
        public T Data;

        [JsonIgnore]
        public string RawText;

        public bool IsSuccess => Code == 0;
    }

    /// <summary>
    /// HTTP 业务层骨架：配置 BaseUrl / Token，封装 JSON GET/POST。
    /// 具体 API 方法按 Town 需求在此类或上层 Manager 中扩展。
    /// </summary>
    public class HttpService
    {
        protected static HttpService _instance;

        public static HttpService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new HttpService();
                }

                return _instance;
            }
        }

        public string BaseUrl { get; private set; }

        public bool HasApiToken => !string.IsNullOrEmpty(_apiToken);

        private string _apiToken = string.Empty;

        public void Init(string baseUrl = null)
        {
            BaseUrl = string.IsNullOrEmpty(baseUrl) ? GameBuildSetting.ApiBaseUrl : baseUrl.TrimEnd('/');
            Debug.Log($"[HttpService] Initialized. BaseUrl={BaseUrl}");
        }

        public void SetApiToken(string apiToken)
        {
            _apiToken = apiToken ?? string.Empty;
        }

        public void ClearApiToken()
        {
            _apiToken = string.Empty;
        }

        public async UniTask<HttpApiResponse<TResponse>> GetAsync<TResponse>(
            string path,
            CancellationToken cancellationToken = default)
        {
            if (!TryBuildRequestUrl(path, out string url, out HttpApiResponse<TResponse> errorResponse))
            {
                return errorResponse;
            }

            HttpHelper.HttpResponse response = await HttpHelper.GetAsync(
                url,
                CreateRequestOptions(cancellationToken));
            return ParseApiResponse<TResponse>(response);
        }

        public async UniTask<HttpApiResponse<TResponse>> PostJsonAsync<TRequest, TResponse>(
            string path,
            TRequest body,
            CancellationToken cancellationToken = default)
        {
            if (!TryBuildRequestUrl(path, out string url, out HttpApiResponse<TResponse> errorResponse))
            {
                return errorResponse;
            }

            string json = body == null ? "{}" : JsonConvert.SerializeObject(body);
            HttpHelper.HttpResponse response = await HttpHelper.PostJsonAsync(
                url,
                json,
                CreateRequestOptions(cancellationToken));
            return ParseApiResponse<TResponse>(response);
        }

        private bool TryBuildRequestUrl<T>(string path, out string url, out HttpApiResponse<T> errorResponse)
        {
            url = null;
            errorResponse = null;

            if (string.IsNullOrEmpty(BaseUrl))
            {
                Debug.LogError("[HttpService] BaseUrl is not configured.");
                errorResponse = CreateErrorResponse<T>("BaseUrl is not configured.");
                return false;
            }

            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[HttpService] path is required.");
                errorResponse = CreateErrorResponse<T>("path is required.");
                return false;
            }

            url = CombineUrl(BaseUrl, path);
            return true;
        }

        private HttpHelper.HttpRequestOptions CreateRequestOptions(CancellationToken cancellationToken)
        {
            var options = new HttpHelper.HttpRequestOptions
            {
                CancellationToken = cancellationToken,
            };

            if (!string.IsNullOrEmpty(_apiToken))
            {
                options.Headers = new Dictionary<string, string>
                {
                    { "Authorization", $"Bearer {_apiToken}" },
                };
            }

            return options;
        }

        private static HttpApiResponse<T> ParseApiResponse<T>(HttpHelper.HttpResponse response)
        {
            if (response == null || !response.IsSuccess)
            {
                string message = response?.Error ?? "HTTP request failed.";
                Debug.LogError($"[HttpService] Request failed: status={response?.StatusCode}, error={message}");
                return CreateErrorResponse<T>(message);
            }

            if (string.IsNullOrEmpty(response.Text))
            {
                return CreateErrorResponse<T>("Empty response body.");
            }

            try
            {
                HttpApiResponse<T> apiResponse = JsonConvert.DeserializeObject<HttpApiResponse<T>>(response.Text);
                if (apiResponse == null)
                {
                    Debug.LogError("[HttpService] Response parse failed: " + response.Text);
                    return CreateErrorResponse<T>("Invalid response payload.");
                }

                apiResponse.RawText = response.Text;
                if (!apiResponse.IsSuccess)
                {
                    Debug.LogError(
                        $"[HttpService] Business failed: code={apiResponse.Code}, msg={apiResponse.Message}");
                }

                return apiResponse;
            }
            catch (JsonException ex)
            {
                Debug.LogError("[HttpService] Response deserialize failed: " + ex.Message);
                return CreateErrorResponse<T>("Response deserialize failed.");
            }
        }

        private static string CombineUrl(string baseUrl, string path)
        {
            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
        }

        private static HttpApiResponse<T> CreateErrorResponse<T>(string message)
        {
            return new HttpApiResponse<T>
            {
                Code = -1,
                Message = message,
            };
        }
    }
}
