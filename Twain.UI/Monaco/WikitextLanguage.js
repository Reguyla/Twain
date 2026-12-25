/**
 * Registers Twain's Wikitext language and syntax tokenizer.
 * Highlighting is visual only and never modifies article text.
 */
function registerWikitextLanguage(monaco) {
    monaco.languages.register({
        id: "wikitext",
        aliases: ["Wikitext", "MediaWiki"]
    });

    monaco.languages.setMonarchTokensProvider("wikitext", {
        defaultToken: "",
        tokenPostfix: ".wikitext",
        ignoreCase: true,

        tokenizer: {
            root: [
                // HTML comments
                [/<!--/, "comment", "@comment"],

                // Protected content
                [/<nowiki\s*\/>/, "tag"],
                [/<nowiki\s*>/, "tag", "@nowiki"],

                // Section headings
                [/^={1,6}.*?={1,6}\s*$/, "heading"],

                // Magic words
                [/__[A-Z][A-Z0-9_]*__/, "keyword"],

                // Redirect directive
                [/^#REDIRECT\b/, "keyword"],

                // Internal links
                [/\[\[/, "link", "@wikilink"],

                // External links
                [/\[(?=https?:\/\/|\/\/)/,
                    "link", "@externalLink"],

                // Template parameters
                [/\{\{\{/, "variable", "@parameter"],

                // Templates
                [/\{\{/, "type", "@template"],

                // Bold and italic markup
                [/'{5}/, "emphasis"],
                [/'{3}/, "strong"],
                [/'{2}/, "emphasis"],

                // HTML and reference tags
                [/<\/?[a-z][\w:-]*(?:[^>"']|"[^"]*"|'[^']*')*>/,
                    "tag"],

                // HTML entities
                [/&(?:#[0-9]+|#x[0-9a-f]+|[a-z][a-z0-9]+);/,
                    "constant"],

                // Horizontal rules
                [/^----+/, "keyword"]
            ],

            comment: [
                [/-->/, "comment", "@pop"],
                [/[^-]+/, "comment"],
                [/./, "comment"]
            ],

            nowiki: [
                [/<\/nowiki\s*>/, "tag", "@pop"],
                [/[^<]+/, ""],
                [/./, ""]
            ],

            wikilink: [
                [/\]\]/, "link", "@pop"],
                [/\|/, "delimiter"],
                { include: "@root" },
                [/[^\[\]{}|<']+/, "link"],
                [/./, "link"]
            ],

            externalLink: [
                [/\]/, "link", "@pop"],
                [/[^\]]+/, "link"]
            ],

            template: [
                [/\}\}/, "type", "@pop"],

                [/(\|)(\s*[^|={}\[\]\r\n]+)(=)/,
                    ["delimiter", "attribute.name", "delimiter"]],

                [/\|/, "delimiter"],

                { include: "@root" },

                [/[^{}[\]|<']+/, ""],
                [/./, ""]
            ],

            parameter: [
                [/\}\}\}/, "variable", "@pop"],
                [/\|/, "delimiter"],
                { include: "@root" },
                [/[^{}[\]|<']+/, "variable"],
                [/./, "variable"]
            ]
        }
    });
}