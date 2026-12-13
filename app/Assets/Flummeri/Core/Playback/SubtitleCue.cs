using System;

namespace Flummeri.Core.Playback
{
    /// <summary>One subtitle: its text (lines joined by \n, with only &lt;i&gt;, &lt;b&gt; and &lt;u&gt; kept) and when it shows.</summary>
    public sealed record SubtitleCue(TimeSpan Start, TimeSpan End, string Text);
}
