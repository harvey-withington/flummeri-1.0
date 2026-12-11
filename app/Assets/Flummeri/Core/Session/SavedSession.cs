using System;
using Flummeri.Core.Library;

namespace Flummeri.Core.Session
{
    /// <summary>The server the user signed in to, and the session it gave them.</summary>
    public sealed record SavedSession(Uri ServerUrl, AuthSession Session);
}
