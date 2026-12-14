# Overlord

A read-only Stealth (XST) hub, served as a Tor website.

It runs next to a Stealth node and shows the chain live: blocks, transactions,
stakers, network stats, market and news. Open it in Tor Browser, nothing to
install. It holds no keys and has no wallet.

![Overlord](screens/overlord.png)

## Features

- Live dashboard: latest block, transactions (1 hour to 30 days), supply, block time
- Explorer for blocks, transactions, addresses and the rich list
- Staker queue, who produced the last block and who is next
- Dark and light theme
- Updates by itself; works with JavaScript off too
- Price and news fetched by the server, visitors never reach outside sites

## Running it

Needs Linux, a synced Stealth node with the explore API on, Tor, and the
ASP.NET Core 10 runtime. Building needs the .NET 10 SDK and `xst-dotnet`
checked out next to this repo.

    cd src/web
    dotnet publish -c Release -r linux-x64 --self-contained false -p:PublishSingleFile=true -o ../../build/linux

Copy `build/linux/overlord` to the server and run it with the `rpcuser` and
`rpcpassword` from `StealthCoin.conf`:

    XST_RPC_USER=... XST_RPC_PASSWORD=... ./overlord

It listens on `127.0.0.1:8080`. Point a Tor hidden service at it in `/etc/tor/torrc`:

    HiddenServiceDir /var/lib/tor/overlord/
    HiddenServicePort 80 127.0.0.1:8080

Restart Tor and open the address from `/var/lib/tor/overlord/hostname`.

---

Copyright (C) 2026 Martin Husar.
