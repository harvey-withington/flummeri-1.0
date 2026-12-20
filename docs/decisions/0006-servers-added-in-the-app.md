# 0006. Servers are added in the app, and plain HTTP is allowed to any of them

Status: accepted
Date: 2026-12-21

## Context

At first FLUMMERI offered only the servers built into a build (from the
private `plan/` repo), kept one signed-in session, and had no way to sign
out, switch servers or add one. Its Android network security config allowed
plain HTTP to the built-in hosts only.

An app has to do all of that: add several servers, switch between them, sign
in and out. And our own server has two addresses, home and Tailscale, of
which only one answers depending on where the headset is.

## Decision

- The user's servers are kept on the headset (`ServerDirectory`), each known
  by Jellyfin's server id, with every address it has answered at (the last
  that worked first) and the user signed in to it. The same server at two
  addresses is one server. The one session kept before is moved over once.
- Opening a server asks all its addresses at once, each with a time limit,
  and takes the first to answer as that server (`AddressFinder`), so neither
  address waits for the other to time out, and another network's machine at
  a home IP is passed over.
- Servers are added from Jellyfin's UDP discovery, from the built-in list,
  or by a typed address (`ServerAddress`: a bare host is tried on 8096 over
  http, then over https). A built-in address that turns out to be a saved
  server joins it, so a server added at home knows its Tailscale address.
- Plain HTTP is allowed to any host (`cleartextTrafficPermitted="true"`).

## Consequences

- Most home Jellyfin servers are plain HTTP on the LAN, so an allow-list of
  hosts can't work once the user adds their own; every Jellyfin client
  allows it. Tokens cross the network in the clear on such servers, as they
  do in Jellyfin's own apps; HTTPS is used whenever the address is https.
- Sign out tells the server to end the session (its token stops working)
  and forgets it on the headset, which happens even if the server can't be
  reached. Removing a server also signs out.
- The built-in list remains, for a build to offer its owner's servers
  without typing.
