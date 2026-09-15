using Newtonsoft.Json;

namespace Dragon.Library
{
    /// <summary>
    /// 通用 JSBridge 消息信封，Unity ↔ Native 收发共用。
    /// data 为自定义字符串；若承载结构化数据，可先序列化为 JSON 再放入 data。
    /// </summary>
    public class JSBMessage
    {
        [JsonProperty("event")]
        public string Event;

        [JsonProperty("data")]
        public string Data;

        public static string ToJson(string eventName, string data)
        {
            return JsonConvert.SerializeObject(new JSBMessage
            {
                Event = eventName,
                Data = data ?? string.Empty
            });
        }

        public static bool TryParse(string json, out JSBMessage message)
        {
            message = null;
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            try
            {
                message = JsonConvert.DeserializeObject<JSBMessage>(json);
                return message != null;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
