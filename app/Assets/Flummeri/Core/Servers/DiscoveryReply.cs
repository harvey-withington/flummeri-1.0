using System;
using Flummeri.Core.Library;
using Newtonsoft.Json;

namespace Flummeri.Core.Servers
{
    /// <summary>
    /// Jellyfin's local discovery: a client broadcasts <see cref="Message"/> to
    /// UDP <see cref="Port"/>, and each server on the network that has
    /// discovery on answers with its address, id and name.
    /// </summary>
    public static class DiscoveryReply
    {
        public const int Port = 7359;

        public const string Message = "who is JellyfinServer?";

        /// <summary>A server's answer, or null if it isn't one (another device, a garbled packet).</summary>
        public static ServerAnswer? Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            ReplyDto? reply;
            try
            {
                reply = JsonConvert.DeserializeObject<ReplyDto>(json!);
            }
            catch (JsonException)
            {
                return null;
            }

            if (reply == null
                || string.IsNullOrEmpty(reply.Id)
                || !Uri.TryCreate(reply.Address, UriKind.Absolute, out var address)
                || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            var name = string.IsNullOrWhiteSpace(reply.Name) ? address.Host : reply.Name!;
            return new ServerAnswer(address, new ServerInfo(reply.Id!, name, string.Empty));
        }

        private sealed class ReplyDto
        {
            public string? Address { get; set; }

            public string? Id { get; set; }

            public string? Name { get; set; }
        }
    }
}
