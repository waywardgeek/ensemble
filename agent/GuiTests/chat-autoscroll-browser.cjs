// Run against a disposable --artifact-renderer-fixture directory; no inference.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('../../edition-2/agent/gui/node_modules/playwright');
const directory = process.argv[2];
(async () => {
    const origin = fs.readFileSync(path.join(directory, 'url'), 'utf8').trim();
    assert.equal(new URL(origin).hostname, '127.0.0.1');
    assert(!['8088', '8089', '8090'].includes(new URL(origin).port));
    const browser = await chromium.launch({ channel: 'chrome', headless: true });
    try {
        for (const width of [1400, 390]) {
            const page = await browser.newPage({ viewport: { width, height: 844 } });
            const errors = [];
            page.on('pageerror', error => errors.push(error.message));
            await page.goto(origin);
            await page.waitForFunction(() => settings !== null && !selectionPending);
            await page.evaluate(() => {
                socket.onclose = null; socket.close(); socket = null;
                let sequence = 1000;
                window.appendScrollMessage = () => {
                    const id = `${agentID}:e${sequence++}:p0`;
                    handle({ type: 'part_final', agent_id: agentID, part_id: id,
                        part: { type: 'text', role: 'assistant',
                            text: 'Synthetic scroll check\n\n' + 'A paragraph of test output. '.repeat(25) } });
                    return id;
                };
                for (let i = 0; i < 12; i++) appendScrollMessage();
            });
            const measure = () => page.evaluate(() => ({ top: transcript.scrollTop,
                gap: transcript.scrollHeight - transcript.clientHeight - transcript.scrollTop }));
            for (const selector of ['#prompt', '#transcript']) {
                await page.locator(selector).focus();
                await page.evaluate(() => { transcript.scrollTop = transcript.scrollHeight; appendScrollMessage(); });
                assert((await measure()).gap <= 1, `${width}: follow at bottom with ${selector} focused`);
            }
            await page.evaluate(() => { transcript.scrollTop = 100; appendScrollMessage(); });
            assert.equal((await measure()).top, 100, `${width}: preserve deliberate scrollback`);
            await page.evaluate(() => { transcript.scrollTop = transcript.scrollHeight; appendScrollMessage(); });
            assert((await measure()).gap <= 1, `${width}: return to bottom resumes following`);
            await page.evaluate(() => {
                handle({ type: 'part_delta', agent_id: agentID, part_id: 'scroll-stream', kind: 'text', chunk: 'Streaming output' });
            });
            await page.waitForTimeout(100);
            await page.evaluate(() => handle({ type: 'part_delta', agent_id: agentID,
                part_id: 'scroll-stream', kind: 'text', chunk: '\n\n' + 'More streamed output. '.repeat(100) }));
            await page.waitForTimeout(100);
            assert((await measure()).gap <= 1, `${width}: streamed growth follows without composer focus`);
            const selected = await page.evaluate(() => {
                const card = [...cards.values()].find(card => card.kind === 'text' && transcript.contains(card.node));
                const range = document.createRange();
                range.selectNodeContents(card.node.querySelector('.message'));
                const selection = getSelection(); selection.removeAllRanges(); selection.addRange(range);
                transcript.scrollTop = transcript.scrollHeight;
                const top = transcript.scrollTop, text = selection.toString();
                appendScrollMessage();
                return { top, text, after: transcript.scrollTop, selected: selection.toString() };
            });
            assert(selected.text.length > 0);
            assert.equal(selected.after, selected.top, `${width}: selection suppresses following`);
            assert.equal(selected.selected, selected.text, `${width}: selection survives new output`);
            await page.evaluate(() => getSelection().removeAllRanges());
            assert.deepEqual(errors, []);
            await page.close();
            console.log(`PASS chat autoscroll ${width}px: focus independence, scrollback, resume, streaming, selection`);
        }
    } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; })
    .finally(() => fs.writeFileSync(path.join(directory, 'stop'), '\n'));
