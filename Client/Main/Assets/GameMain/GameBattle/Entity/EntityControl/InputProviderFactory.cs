public static class InputProviderFactory
{
    public static IInputProvider Create(ControlAuthority authority)
    {
        IInputProvider provider;
        switch (authority)
        {
            case ControlAuthority.LocalHuman:
                provider = new LocalInputProvider();
                break;
            case ControlAuthority.RemoteHuman:
                provider = new NetworkInputProvider();
                break;
            case ControlAuthority.AI:
                provider = new AIInputProvider();
                break;
            default:
                provider = new EmptyInputProvider();
                break;
        }

        provider.Init();
        return provider;
    }
}
