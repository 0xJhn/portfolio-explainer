import { AppHarness } from '../../testing/app-harness';
import { overview } from '../../testing/test-data';

async function openClients(): Promise<AppHarness> {
  const app = await AppHarness.openLoaded('/clients');
  await app.answer('/api/overview?month=2026-02', overview);
  return app;
}

describe('Clients page', () => {
  it('adds all clients up and starts with the biggest loss', async () => {
    const app = await openClients();

    expect(app.text).toContain('€300,000');
    expect(app.text).toContain('1 of 2 clients gained, 1 lost.');
    expect(app.rows).toEqual(['Client B', 'Client A']);
  });

  it('sorts by the column that you click, and turns around on the second click', async () => {
    const app = await openClients();
    await app.click('Client');
    expect(app.rows).toEqual(['Client A', 'Client B']);

    await app.click('Client');
    expect(app.rows).toEqual(['Client B', 'Client A']);
    expect(app.find('th[aria-sort]').getAttribute('aria-sort')).toBe('descending');
  });

  it('filters by name and says so when nobody matches', async () => {
    const app = await openClients();
    await app.type('input[type=search]', 'client a');
    expect(app.rows).toEqual(['Client A']);

    await app.type('input[type=search]', 'xyz');
    expect(app.text).toContain('No client has “xyz” in their name.');
  });

  it('invites you to add a client when there are none', async () => {
    const app = await AppHarness.openLoaded('/clients');
    await app.answer('/api/overview?month=2026-02', { ...overview, clients: [] });

    expect(app.text).toContain('No clients yet');
  });
});
