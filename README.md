# Overlord

A Stealth (XST) hub served as a Tor website. It runs beside a Stealth daemon and
answers read-only: explorer, network stats, stakers, news, market and the rest of
the board. Anyone with Tor Browser can open it, nothing to install.

No JavaScript, nothing loaded from outside the onion, and no wallet - it holds no
keys, signs nothing and spends nothing. Price and news are fetched by the server
through Tor and cached, so visitors never reach CoinPaprika or GitHub themselves.

## Running it

Linux, beside a synced Stealth daemon with the explore API on. Building needs
`xst-dotnet` checked out next to this repo.

**1. Build it** (on any machine with the .NET 10 SDK):

    cd src/web
    dotnet publish -c Release -r linux-x64 --self-contained false \
        -p:PublishSingleFile=true -p:DebugType=none -o ../../build/linux

**2. Copy it to the server:**

    scp build/linux/overlord user@server:~

**3. The ASP.NET Core 8 runtime**, once, on the server:

    sudo apt update && sudo apt install -y aspnetcore-runtime-10.0

**4. Run it.** The credentials are the `rpcuser` and `rpcpassword` from
`StealthCoin.conf`:

    chmod +x overlord
    XST_RPC_USER=... XST_RPC_PASSWORD=... ./overlord

It listens on `127.0.0.1:8080` and refuses to start if the daemon does not answer.
`OVERLORD_PORT` changes the port, `OVERLORD_SOCKS` the Tor proxy used for price
and news (default `socks5://127.0.0.1:9050`).

**5. The hidden service.** Append to `/etc/tor/torrc`:

    HiddenServiceDir /var/lib/tor/overlord/
    HiddenServiceVersion 3
    HiddenServicePort 80 127.0.0.1:8080

On Tor 0.4.8 or newer also add `HiddenServicePoWDefensesEnabled 1`. Then:

    sudo systemctl restart tor@default
    sudo cat /var/lib/tor/overlord/hostname

Open that address in Tor Browser. Open no ports - the site listens on loopback and
Tor reaches it locally.

## Requirements

StealthCoind v3.3.5.0 or newer with the explore API on, `xst-dotnet` beside this
repo, .NET 10 SDK to build, ASP.NET Core 10 runtime and Tor on the server.

## Status

Not yet true:

- one server, one daemon: visitors trust whoever runs it
- no flood protection on Tor older than 0.4.8

![The board](screens/OverlordBoard.png)

![The network](screens/OverlordNetwork.png)

https://www.youtube.com/watch?v=OGabLixm0Qs

---

Experimental software, published for testing and development. No guarantees are
made about stability, security or reliability. It contains no wallet operations
of any kind. The author operates no public hub, and any hub claiming to be the
author's is not.

Copyright (C) 2026 Martin Husar. No license is granted: the source is published
for review and verification only, not for reuse, modification or redistribution.
Third-party components remain under their own licenses.
