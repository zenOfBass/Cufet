// The little markdown the bubbles take: `code`, **bold** and *italics*. No browser code, so the test
// can put every line of every lesson through it.

export function escapeHtml(text: string): string {
    return text.replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c] ?? c);
}

export function inline(text: string): string {
    return escapeHtml(text)
        // ★ An asterisk in code is times, never a mark for italics. Play-tested: `*` and
        // `{answer * 2}` in one line paired up, and both went missing.
        .replace(/`([^`]+)`/g, (_, code: string) => `<code>${code.replace(/\*/g, '&#42;')}</code>`)
        .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
        .replace(/\*([^*]+)\*/g, '<em>$1</em>');
}
