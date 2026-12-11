// Lets records and init-only setters compile on netstandard2.1 and in Unity,
// whose base class library doesn't define this marker type.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
