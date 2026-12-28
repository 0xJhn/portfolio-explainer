import { AppHarness, textOf } from '../../testing/app-harness';
import { clients, report } from '../../testing/test-data';

async function answerLists(app: AppHarness): Promise<void> {
  await app.answer('/api/templates', [{ id: 'careful', name: 'Careful' }]);
  await app.answer('/api/instruments?month=2026-02', [
    { id: 'ASML', name: 'ASML', assetClass: 'Stock', startPrice: 100 },
    { id: 'BTC', name: 'Bitcoin', assetClass: 'Crypto', startPrice: 50_000 },
  ]);
}

async function openAddDialog(): Promise<AppHarness> {
  const app = await AppHarness.openLoaded('/portfolio');
  await app.click('Add client');
  await answerLists(app);
  await app.answer('/api/templates/random/draft?month=2026-02', {
    name: 'Anna Bos',
    holdings: [{ instrumentId: 'ASML', quantity: 20 }],
  });
  return app;
}

describe('Client dialogs', () => {
  it('adds a client that starts with random holdings', async () => {
    const app = await openAddDialog();
    expect(app.find<HTMLSelectElement>('.holdings li select').value).toBe('ASML');
    expect(textOf(app.find('.holdings li'))).toContain('(€2,000)');

    await app.type('.holdings li input', '30');
    await app.click('Add holding');
    expect(textOf(app.find('.total'))).toBe('Total (€13,000)');
    expect(app.button('Add holding').disabled).toBe(true);

    await app.click('Save');
    const post = app.http.expectOne({ method: 'POST', url: '/api/clients' });
    expect(post.request.body).toEqual({
      name: 'Anna Bos',
      holdings: [
        { instrumentId: 'ASML', quantity: 30 },
        { instrumentId: 'BTC', quantity: 0.2 },
      ],
    });
    post.flush({ ...post.request.body, id: 'new' });
    await app.settle();
    await app.answer('/api/clients', [...clients, { id: 'new', name: 'Anna Bos' }]);

    expect(app.page.querySelector('dialog')).toBeNull();
    expect(app.url).toBe('/portfolio/new');
    expect(app.find<HTMLSelectElement>('.client').value).toBe('new');
    expect(textOf(app.find('.notice'))).toBe('Saved Anna Bos');
    app.http.expectOne('/api/clients/new/attribution?month=2026-02');
  });

  it('changes a client and loads the report again', async () => {
    const app = await AppHarness.openReport();
    await app.click('Edit');
    await answerLists(app);
    await app.answer('/api/clients/a', {
      ...clients[0],
      holdings: [
        { instrumentId: 'ASML', quantity: 20 },
        { instrumentId: 'BTC', quantity: 1 },
      ],
    });

    await app.click('Remove holding');
    await app.click('Save');
    const put = app.http.expectOne({ method: 'PUT', url: '/api/clients/a' });
    expect(put.request.body.holdings).toEqual([{ instrumentId: 'BTC', quantity: 1 }]);
    put.flush({ ...put.request.body, id: 'a' });
    await app.settle();

    await app.answer('/api/clients/a/attribution?month=2026-02', { ...report, returnPercent: 7 });
    expect(textOf(app.find('.figure'))).toBe('+7.0%');
    app.http.expectOne('/api/clients/a/explanation?month=2026-02');
    app.http.expectOne('/api/clients/a/history');
  });

  it('shows why a client was refused and keeps the form open', async () => {
    const app = await openAddDialog();
    await app.click('Save');
    app.http
      .expectOne({ method: 'POST', url: '/api/clients' })
      .flush(
        { errors: { holdings: ['Use every investment only once.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await app.settle();

    expect(textOf(app.find('form [role=alert]'))).toBe('Use every investment only once.');
  });

  it('deletes a client only after a confirmation', async () => {
    const app = await AppHarness.openLoaded('/portfolio/a');
    await app.click('Delete');
    app.http.expectNone({ method: 'DELETE', url: '/api/clients/a' });
    expect(textOf(app.find('dialog h2'))).toBe('Delete Client A?');

    app.find('dialog .primary').click();
    await app.settle();
    app.http.expectOne({ method: 'DELETE', url: '/api/clients/a' }).flush(null);
    await app.settle();

    expect(app.page.querySelector('dialog')).toBeNull();
    expect(app.url).toBe('/portfolio');
    await app.answer('/api/clients', [clients[1]]);
    expect(app.find<HTMLSelectElement>('.client').value).toBe('b');
  });

  it('says so when a client could not be deleted', async () => {
    const app = await AppHarness.openLoaded('/portfolio/a');
    await app.click('Delete');
    app.find('dialog .primary').click();
    await app.settle();
    app.http
      .expectOne({ method: 'DELETE', url: '/api/clients/a' })
      .error(new ProgressEvent('error'));
    await app.settle();

    expect(textOf(app.find('dialog [role=alert]'))).toContain('Client A could not be deleted');
  });
});
