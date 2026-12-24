namespace Overlord.Explorer
{
    public class HubLink
    {
        public string Label;
        public string Url;
        public string Note;
        public string Icon;
        public bool Outline;

        public HubLink(string label, string url, string note, string icon = null, bool outline = false)
        {
            Label = label;
            Url = url;
            Note = note;
            Icon = icon;
            Outline = outline;
        }
    }

    public static class HubLinks
    {
        // Brand icons (GitHub and the socials) are from Simple Icons, CC0.
        public static readonly HubLink[] Project =
        {
            new HubLink("Website", "https://stealth.org/", "stealth.org",
                "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM3 12h18M12 3c2.5 2.5 3.8 5.5 3.8 9s-1.3 6.5-3.8 9c-2.5-2.5-3.8-5.5-3.8-9S9.5 5.5 12 3z", true),
            new HubLink("StealthMonitor", "https://www.stealthmonitor.org/", "the network monitor",
                "M3 12h4l3-7 4 14 3-7h4", true),
            new HubLink("GitHub", "https://github.com/Stealth-R-D-LLC", "source code and releases", "M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12")
        };

        public static readonly HubLink[] Socials =
        {
            new HubLink("Discord", "https://discord.com/invite/qGwMQQeRPm", "the busiest room", "M20.317 4.3698a19.7913 19.7913 0 00-4.8851-1.5152.0741.0741 0 00-.0785.0371c-.211.3753-.4447.8648-.6083 1.2495-1.8447-.2762-3.68-.2762-5.4868 0-.1636-.3933-.4058-.8742-.6177-1.2495a.077.077 0 00-.0785-.037 19.7363 19.7363 0 00-4.8852 1.515.0699.0699 0 00-.0321.0277C.5334 9.0458-.319 13.5799.0992 18.0578a.0824.0824 0 00.0312.0561c2.0528 1.5076 4.0413 2.4228 5.9929 3.0294a.0777.0777 0 00.0842-.0276c.4616-.6304.8731-1.2952 1.226-1.9942a.076.076 0 00-.0416-.1057c-.6528-.2476-1.2743-.5495-1.8722-.8923a.077.077 0 01-.0076-.1277c.1258-.0943.2517-.1923.3718-.2914a.0743.0743 0 01.0776-.0105c3.9278 1.7933 8.18 1.7933 12.0614 0a.0739.0739 0 01.0785.0095c.1202.099.246.1981.3728.2924a.077.077 0 01-.0066.1276 12.2986 12.2986 0 01-1.873.8914.0766.0766 0 00-.0407.1067c.3604.698.7719 1.3628 1.225 1.9932a.076.076 0 00.0842.0286c1.961-.6067 3.9495-1.5219 6.0023-3.0294a.077.077 0 00.0313-.0552c.5004-5.177-.8382-9.6739-3.5485-13.6604a.061.061 0 00-.0312-.0286zM8.02 15.3312c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9555-2.4189 2.157-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.9555 2.4189-2.1569 2.4189zm7.9748 0c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9554-2.4189 2.1569-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.946 2.4189-2.1568 2.4189Z"),
            new HubLink("X", "https://twitter.com/stealthsend", "announcements", "M14.234 10.162 22.977 0h-2.072l-7.591 8.824L7.251 0H.258l9.168 13.343L.258 24H2.33l8.016-9.318L16.749 24h6.993zm-2.837 3.299-.929-1.329L3.076 1.56h3.182l5.965 8.532.929 1.329 7.754 11.09h-3.182z"),
            new HubLink("Telegram", "https://t.me/stealthsend", "chat group", "M11.944 0A12 12 0 0 0 0 12a12 12 0 0 0 12 12 12 12 0 0 0 12-12A12 12 0 0 0 12 0a12 12 0 0 0-.056 0zm4.962 7.224c.1-.002.321.023.465.14a.506.506 0 0 1 .171.325c.016.093.036.306.02.472-.18 1.898-.962 6.502-1.36 8.627-.168.9-.499 1.201-.82 1.23-.696.065-1.225-.46-1.9-.902-1.056-.693-1.653-1.124-2.678-1.8-1.185-.78-.417-1.21.258-1.91.177-.184 3.247-2.977 3.307-3.23.007-.032.014-.15-.056-.212s-.174-.041-.249-.024c-.106.024-1.793 1.14-5.061 3.345-.48.33-.913.49-1.302.48-.428-.008-1.252-.241-1.865-.44-.752-.245-1.349-.374-1.297-.789.027-.216.325-.437.893-.663 3.498-1.524 5.83-2.529 6.998-3.014 3.332-1.386 4.025-1.627 4.476-1.635z"),
            new HubLink("Reddit", "https://www.reddit.com/r/StealthSend/", "r/StealthSend", "M12 0C5.373 0 0 5.373 0 12c0 3.314 1.343 6.314 3.515 8.485l-2.286 2.286C.775 23.225 1.097 24 1.738 24H12c6.627 0 12-5.373 12-12S18.627 0 12 0Zm4.388 3.199c1.104 0 1.999.895 1.999 1.999 0 1.105-.895 2-1.999 2-.946 0-1.739-.657-1.947-1.539v.002c-1.147.162-2.032 1.15-2.032 2.341v.007c1.776.067 3.4.567 4.686 1.363.473-.363 1.064-.58 1.707-.58 1.547 0 2.802 1.254 2.802 2.802 0 1.117-.655 2.081-1.601 2.531-.088 3.256-3.637 5.876-7.997 5.876-4.361 0-7.905-2.617-7.998-5.87-.954-.447-1.614-1.415-1.614-2.538 0-1.548 1.255-2.802 2.803-2.802.645 0 1.239.218 1.712.585 1.275-.79 2.881-1.291 4.64-1.365v-.01c0-1.663 1.263-3.034 2.88-3.207.188-.911.993-1.595 1.959-1.595Zm-8.085 8.376c-.784 0-1.459.78-1.506 1.797-.047 1.016.64 1.429 1.426 1.429.786 0 1.371-.369 1.418-1.385.047-1.017-.553-1.841-1.338-1.841Zm7.406 0c-.786 0-1.385.824-1.338 1.841.047 1.017.634 1.385 1.418 1.385.785 0 1.473-.413 1.426-1.429-.046-1.017-.721-1.797-1.506-1.797Zm-3.703 4.013c-.974 0-1.907.048-2.77.135-.147.015-.241.168-.183.305.483 1.154 1.622 1.964 2.953 1.964 1.33 0 2.47-.81 2.953-1.964.057-.137-.037-.29-.184-.305-.863-.087-1.795-.135-2.769-.135Z"),
            new HubLink("Medium", "https://medium.com/stealthsend", "long form posts", "M4.21 0A4.201 4.201 0 0 0 0 4.21v15.58A4.201 4.201 0 0 0 4.21 24h15.58A4.201 4.201 0 0 0 24 19.79v-1.093c-.137.013-.278.02-.422.02-2.577 0-4.027-2.146-4.09-4.832a7.592 7.592 0 0 1 .022-.708c.093-1.186.475-2.241 1.105-3.022a3.885 3.885 0 0 1 1.395-1.1c.468-.237 1.127-.367 1.664-.367h.023c.101 0 .202.004.303.01V4.211A4.201 4.201 0 0 0 19.79 0Zm.198 5.583h4.165l3.588 8.435 3.59-8.435h3.864v.146l-.019.004c-.705.16-1.063.397-1.063 1.254h-.003l.003 10.274c.06.676.424.885 1.063 1.03l.02.004v.145h-4.923v-.145l.019-.005c.639-.144.994-.353 1.054-1.03V7.267l-4.745 11.15h-.261L6.15 7.569v9.445c0 .857.358 1.094 1.063 1.253l.02.004v.147H4.405v-.147l.019-.004c.705-.16 1.065-.397 1.065-1.253V6.987c0-.857-.358-1.094-1.064-1.254l-.018-.004zm19.25 3.668c-1.086.023-1.733 1.323-1.813 3.124H24V9.298a1.378 1.378 0 0 0-.342-.047Zm-1.862 3.632c-.1 1.756.86 3.239 2.204 3.634v-3.634z")
        };

        public static readonly HubLink[] Tools =
        {
            new HubLink("stealth-agent-tools",
                "https://github.com/Stealth-R-D-LLC/stealth-agent-tools",
                "Tooling that lets AI agents use Stealth as a payment rail. Ships an MCP server "
                + "with 30 read only tools for querying chain state, stakers and addresses, plus an "
                + "x402 compatible paywall that gates any API behind XST payments."),

            new HubLink("stealth-key-tool",
                "https://github.com/Stealth-R-D-LLC/stealth-key-tool",
                "CLI utility for deriving keys and addresses from a BIP39 mnemonic. Supports BIP44 "
                + "derivation for any coin, WIF ready private keys, and phrase generation and "
                + "validation. Minimal dependencies, meant to be run on an air gapped machine."),

            new HubLink("stealthjs-lib",
                "https://github.com/barrage/stealthjs-lib",
                "JavaScript client for the Stealth RPC daemon, published on npm. Covers the full "
                + "surface, wallet, blockchain queries, address indexing and qPoS staker commands, "
                + "with a generic request() escape hatch for anything not wrapped."),

            new HubLink("xst-dotnet",
                "https://github.com/mahusar/xst-dotnet",
                "NET client for the Stealth RPC daemon, one netstandard2.0 assembly for Unity and "
                + "NET. Covers 103 of 129 methods, wallet, blockchain queries, address indexing, "
                + "extended keys and qPoS staker queries, with a generic InvokeAsync() escape hatch "
                + "for anything not wrapped."),

            new HubLink("stealth-unity-sdk",
                "https://github.com/mahusar/stealth-unity-sdk",
                "Unity toolkit for integrating XST into a game, with a built in wallet UI. Talks to "
                + "a local StealthCoind over JSON-RPC."),

            new HubLink("stealth-daemon-tool",
                "https://github.com/mahusar/stealth-daemon-tool",
                "Shell script for managing common StealthCoind tasks, so routine node operations do "
                + "not have to be typed out by hand.")
        };

        public static readonly HubLink[] Markets =
        {
            new HubLink("NOFINEX", "https://www.nofinex.com/market/pair/XST-USDT.html",
                "XST / USDT, the only market CoinPaprika lists")
        };

        public static readonly HubLink[] Wallets =
        {
            new HubLink("StealthSend desktop",
                "https://github.com/Stealth-R-D-LLC/stealthsend-desktop/releases",
                "Windows, macOS and Linux"),
            new HubLink("iOS", "https://apps.apple.com/app/stealthsend/id1555497657", ""),
            new HubLink("Android",
                "https://play.google.com/store/apps/details?id=com.stealth.wallet", ""),
            new HubLink("Applications page", "https://stealth.org/apps/", "the official list")
        };

        public static readonly HubLink[] Official =
        {
            new HubLink("Stealth on GitHub", "https://github.com/Stealth-R-D-LLC", "the daemon and wallets"),
            new HubLink("Daemon source", "https://github.com/Stealth-R-D-LLC/Stealth", ""),
            new HubLink("qPoS whitepaper",
                "https://github.com/Stealth-R-D-LLC/Stealth/wiki/Stealth-Quantum-PoS-(qPoS)", "")
        };

        public static readonly HubLink[] Mine =
        {
            new HubLink("Overlord", "https://github.com/mahusar/overlord", "this application"),
            new HubLink("xst-dotnet", "https://github.com/mahusar/xst-dotnet",
                "the RPC client underneath"),
            new HubLink("Unity SDK", "https://github.com/mahusar/stealth-unity-sdk", ""),
            new HubLink("StealthDragons", "https://github.com/mahusar/StealthDragons", "the card game"),
            new HubLink("Dragonator add-ons", "https://github.com/mahusar/dragonator-addons", ""),
            new HubLink("Tor transport", "https://github.com/mahusar/mirror-tor-transport", "")
        };
    }
}
