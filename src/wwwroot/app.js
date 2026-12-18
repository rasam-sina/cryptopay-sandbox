const el = id => document.getElementById(id);
let request = 0;

async function query(path, body, render) {
  const id = ++request;
  try {
    const response = await fetch(path, body === null ? {} : {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });
    const data = await response.json().catch(() => null);
    if (id !== request) return;
    if (!response.ok) throw new Error(data?.error ?? 'Check the input values.');
    el('error').textContent = '';
    render(data);
  } catch (error) {
    if (id === request) el('error').textContent = error.message;
  }
}

const stream = [
  { id: 'TX-A', amount: 75, confirmations: 1 },
  { id: 'TX-A', amount: 75, confirmations: 2 },
  { id: 'TX-B', amount: 45, confirmations: 1 },
  { id: 'TX-B', amount: 45, confirmations: 2 },
  { id: 'TX-A', amount: 75, confirmations: 3 },
  { id: 'TX-B', amount: 45, confirmations: 3 },
  { id: 'TX-C', amount: 10, confirmations: 3 }
];
let cursor = 3;
let transfers = stream.slice(0, cursor);

function refresh() {
  const required = Number(el('required').value);
  el('advance').disabled = cursor === stream.length || transfers.length >= 50;
  el('repeat').disabled = !transfers.length || transfers.length >= 50;
  el('events').replaceChildren(...transfers.map(t => {
    const row = document.createElement('div');
    row.className = 'line';
    for (const value of [t.id, t.amount.toFixed(2), t.confirmations + ' / ' + required + ' conf.']) {
      const field = document.createElement(value === t.id ? 'b' : 'span');
      field.textContent = value;
      row.append(field);
    }
    return row;
  }));
  query('/preview', { due: 120, required, expired: el('expired').checked, transfers }, data => {
    const r = data.result;
    el('paid').textContent = r.settled.toFixed(2);
    el('meter').value = r.settled;
    el('state').textContent = r.state;
    el('pending').textContent = r.pending.toFixed(2) + ' pending';
    el('left').textContent = r.remaining.toFixed(2) + ' outstanding';
    el('payload').textContent = JSON.stringify(JSON.parse(data.payload), null, 2);
    el('check').textContent = data.verified ? '✓ HMAC verified' : 'Invalid signature';
    el('replays').textContent = 'Repeated observations merged by transfer ID · ' + r.replays;
  });
}
el('advance').onclick = () => { transfers.push(stream[cursor++]); refresh(); };
el('repeat').onclick = () => { transfers.push(transfers.at(-1)); refresh(); };
el('reset').onclick = () => {
  transfers = [];
  cursor = 0;
  el('expired').checked = false;
  el('required').value = '2';
  refresh();
};
el('required').onchange = el('expired').onchange = refresh;
refresh();
