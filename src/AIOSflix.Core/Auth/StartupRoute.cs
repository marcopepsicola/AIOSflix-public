using AIOSflix.Core.Data;

namespace AIOSflix.Core.Auth
{
    public enum StartRoute { SignIn, Profiles }

    /// <summary>First screen: the profile picker when a session (cookie + server) was saved, else sign-in.</summary>
    public static class StartupRoute
    {
        public static StartRoute Choose(ISecureStore store)
        {
            bool ok = !string.IsNullOrEmpty(store.Get(StoreKeys.Cookie)) && !string.IsNullOrEmpty(store.Get(StoreKeys.Server));
            return ok ? StartRoute.Profiles : StartRoute.SignIn;
        }
    }
}
