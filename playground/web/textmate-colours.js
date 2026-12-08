// How the editor gets VS Code's colours: vscode-textmate matches the theme, Monaco only paints.
//
// Monaco matches a theme against ONE string per token, by dotted prefix. VS Code matches it against
// the token's whole scope stack, and where nothing matches a scope it falls back to the scope
// around it. Handing Monaco the innermost scope therefore lost every colour that came from an
// outer scope: inside a string's `{…}` the theme has no rule, VS Code showed the string's colour,
// and the playground showed plain text.
//
// So vscode-textmate, given the theme, does the matching — VS Code's own code doing VS Code's own
// matching — and hands back each token's colour and style packed in one number. This turns that
// number into a token name Monaco can look up, and writes the one rule per name that paints it.
// The editor and VS Code then agree by construction, not by a converter's imitation of the rules.
//
// Used by web/cufet-language.ts in the page and by test/theme.test.mjs under Node, so the test
// runs the code the page runs.

// @ts-check

// vscode-textmate's EncodedTokenAttributes: where each part of a token's metadata lives.
/** @param {number} m */
const TOKEN_TYPE = m => (m & 0x00000300) >>> 8;
/** @param {number} m */
const FONT_STYLE = m => (m & 0x00007800) >>> 11;
/** @param {number} m */
const FOREGROUND = m => (m & 0x00ff8000) >>> 15;

// ★ The token's standard type rides along as a last segment. Monaco reads `comment`, `string` and
// `regex` out of a token's name to decide where brackets and quotes auto-close; a bare `tm5-0`
// would have made every string look like code to it. A rule for `tm5-0` still matches
// `tm5-0.string`, because Monaco's matching is by dotted prefix.
const TYPE_SEGMENT = ['', '.comment', '.string', '.regex'];

/**
 * The Monaco token name for a token's vscode-textmate metadata.
 * @param {number} metadata
 * @returns {string}
 */
export function monacoTokenName(metadata) {
    return `tm${FOREGROUND(metadata)}-${FONT_STYLE(metadata)}${TYPE_SEGMENT[TOKEN_TYPE(metadata)] ?? ''}`;
}

/** @type {ReadonlyArray<readonly [number, string]>} */
const STYLE_WORDS = [[1, 'italic'], [2, 'bold'], [4, 'underline'], [8, 'strikethrough']];

/** @param {number} bits */
function fontStyleWords(bits) {
    return STYLE_WORDS.filter(([bit]) => bits & bit).map(([, word]) => word).join(' ');
}

/**
 * The Monaco rules painting every name monacoTokenName can give, for the registry's colour map:
 * each colour in each of the sixteen combinations of style. An empty fontStyle is written out, not
 * left off, so that no other rule's style can reach these tokens.
 * @param {readonly string[]} colorMap  the registry's getColorMap(): index 0 is unused
 * @returns {{ token: string, foreground: string, fontStyle: string }[]}
 */
export function monacoRulesFor(colorMap) {
    /** @type {{ token: string, foreground: string, fontStyle: string }[]} */
    const rules = [];
    colorMap.forEach((color, id) => {
        if (!color) return;
        for (let style = 0; style < 16; style++)
            rules.push({ token: `tm${id}-${style}`, foreground: color, fontStyle: fontStyleWords(style) });
    });
    return rules;
}

/**
 * A line's tokens as Monaco takes them, from vscode-textmate's `tokenizeLine2` result: pairs of
 * (start offset, metadata).
 * @param {Uint32Array} encoded
 * @returns {{ startIndex: number, scopes: string }[]}
 */
export function monacoTokens(encoded) {
    /** @type {{ startIndex: number, scopes: string }[]} */
    const tokens = [];
    for (let i = 0; i + 1 < encoded.length; i += 2)
        tokens.push({ startIndex: encoded[i] ?? 0, scopes: monacoTokenName(encoded[i + 1] ?? 0) });
    return tokens;
}
