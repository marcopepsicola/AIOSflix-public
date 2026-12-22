using System;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;

namespace AIOSflix.Tv.Ui
{
    /// <summary>Server URL, username (config UUID or alias), password; Sign In or Try demo.</summary>
    public sealed class SignInScreen : FormScreen
    {
        public SignInScreen(AppServices svc) : base(svc, "Sign In",
            new[] { "Server URL", "Username (UUID or alias)", "Password" },
            new[] { false, false, true },
            new[] { "https://", "", "" },
            new[] { "Sign In", "Try demo" })
        { }

        protected override async Task OnButtonAsync(int index)
        {
            if (index == 1)
            {
                Svc.UseDemo();
                SetStatus("", false);
                Svc.Push(new ProfileScreen(Svc));
                return;
            }
            string url = Fields[0].Text.Trim(), user = Fields[1].Text.Trim(), pw = Fields[2].Text;
            if (url.Length == 0 || user.Length == 0 || pw.Length == 0) throw new AioException(AioErrorKind.BadResponse, "Fill in the server, username and password.");
            if (url.IndexOf("://", StringComparison.Ordinal) < 0) url = "https://" + url;
            Uri server;
            if (!Uri.TryCreate(url, UriKind.Absolute, out server) || (server.Scheme != "http" && server.Scheme != "https"))
                throw new AioException(AioErrorKind.BadResponse, "That server address does not look right. Example: https://aio.example.com");
            var session = await Svc.Client.SignInAsync(server, user, pw, CancellationToken.None);
            // Best effort: a failure here must not fail sign-in (the profile tile then asks for Add profile).
            string enc = null;
            try { enc = await Svc.Client.GetEncryptedPasswordAsync(server, user, pw, CancellationToken.None); }
            catch (Exception) { }
            Svc.SaveSession(server, session, enc);
            Fields[2].Set("");
            SetStatus("", false);
            Svc.Push(new ProfileScreen(Svc));
        }
    }

    /// <summary>Add a profile to the signed-in account: config UUID, its password, and a name.</summary>
    public sealed class AddProfileScreen : FormScreen
    {
        readonly Action _added;

        public AddProfileScreen(AppServices svc, Action added) : base(svc, "Add profile",
            new[] { "Config UUID", "Password", "Profile name" },
            new[] { false, true, false },
            new[] { "", "", "TV" },
            new[] { "Add profile", "Cancel" })
        { _added = added; }

        protected override async Task OnButtonAsync(int index)
        {
            if (index == 1) { Svc.Pop(); return; }
            string uuid = Fields[0].Text.Trim(), pw = Fields[1].Text, label = Fields[2].Text.Trim();
            if (uuid.Length == 0 || pw.Length == 0 || label.Length == 0) throw new AioException(AioErrorKind.BadResponse, "Fill in the UUID, password and name.");
            await Svc.Client.AddProfileAsync(uuid, pw, label, null, CancellationToken.None);
            Fields[1].Set("");
            SetStatus("", false);
            Svc.Pop();
            _added();
        }
    }
}
