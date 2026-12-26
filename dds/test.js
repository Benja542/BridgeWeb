// Tjekker det indtjekkede WASM mod en brute force-løser på små slutspil. Brug: node dds/test.js
const fs = require('fs');
const path = require('path');
const dir = path.join(__dirname, '../src/Bridge.Web/wwwroot/dds');
const BridgeDD = require(path.join(dir, 'bridge_dd.js'));

let seed = 12345;
const rnd = n => { seed = (Math.imul(seed, 1103515245) + 12345) >>> 0; return (seed >>> 8) % n; };

function deal(n) { // n kort pr. hånd
  const deck = [];
  for (let s = 0; s < 4; s++) for (let r = 2; r <= 14; r++) deck.push([s, r]);
  for (let i = 51; i > 0; i--) { const j = rnd(i + 1); [deck[i], deck[j]] = [deck[j], deck[i]]; }
  return [0, 1, 2, 3].map(h => deck.slice(h * n, h * n + n));
}

const beats = (a, b, t) => (a[0] === b[0] ? a[1] > b[1] : a[0] === t);
function winner(trick, first, t) {
  let w = 0;
  for (let i = 1; i < 4; i++) if (beats(trick[i], trick[w], t)) w = i;
  return (first + w) % 4;
}
function legal(hand, trick) {
  if (!trick.length) return hand;
  const f = hand.filter(c => c[0] === trick[0][0]);
  return f.length ? f : hand;
}
// N/S' stik herfra
function minimax(hands, t, first, trick) {
  if (trick.length === 4) {
    const w = winner(trick, first, t);
    return (w % 2 === 0 ? 1 : 0) + minimax(hands, t, w, []);
  }
  const p = (first + trick.length) % 4;
  if (!hands[p].length) return 0;
  const max = p % 2 === 0;
  let best = max ? -1 : 99;
  for (const c of legal(hands[p], trick)) {
    const h = hands.slice();
    h[p] = h[p].filter(x => x !== c);
    const v = minimax(h, t, first, [...trick, c]);
    best = max ? Math.max(best, v) : Math.min(best, v);
  }
  return best;
}

BridgeDD({ wasmBinary: fs.readFileSync(path.join(dir, 'bridge_dd.wasm')) }).then(M => {
  const cards = M._malloc(64), out = M._malloc(256), tr = M._malloc(32);
  const setCards = hands => {
    for (let h = 0; h < 4; h++) for (let s = 0; s < 4; s++) {
      M.HEAPU32[(cards >> 2) + h * 4 + s] = hands[h].filter(c => c[0] === s).reduce((a, c) => a | (1 << c[1]), 0);
    }
  };
  const int = i => M.HEAP32[(out >> 2) + i];
  let checks = 0, errors = 0;
  const check = (ok, what) => { checks++; if (!ok && ++errors < 10) console.log('FEJL', what); };

  for (let it = 0; it < 2000; it++) {
    const n = 1 + rnd(4), t = rnd(5), first = rnd(4), k = rnd(4);
    const hands = deal(n), trick = [];
    for (let i = 0; i < k; i++) {
      const p = (first + i) % 4, l = legal(hands[p], trick), c = l[rnd(l.length)];
      trick.push(c);
      hands[p] = hands[p].filter(x => x !== c);
    }
    setCards(hands);
    trick.forEach((c, i) => { M.HEAP32[(tr >> 2) + 2 * i] = c[0]; M.HEAP32[(tr >> 2) + 2 * i + 1] = c[1]; });
    check(M._dd_solve(t, first, tr, k, cards, out) === 1, `solve n=${n} k=${k}`);

    const p = (first + k) % 4, l = legal(hands[p], trick), got = new Map();
    for (let i = 0; i < int(0); i++) got.set(int(1 + 3 * i) * 100 + int(2 + 3 * i), int(3 + 3 * i));
    check(got.size === l.length, `antal kort ${got.size} != ${l.length}`);
    for (const c of l) {
      const h = hands.slice();
      h[p] = h[p].filter(x => x !== c);
      const ns = minimax(h, t, first, [...trick, c]);
      const expected = p % 2 === 0 ? ns : n - ns;
      check(got.get(c[0] * 100 + c[1]) === expected, `n=${n} t=${t} k=${k} kort=${c}`);
    }

    if (k === 0) {
      const declarer = rnd(4);
      const ns = minimax(hands, t, (declarer + 1) % 4, []);
      check(M._dd_tricks(t, declarer, cards) === (declarer % 2 === 0 ? ns : n - ns), `tricks n=${n} t=${t}`);
    }
  }

  // Par: N har alle spar, øst alle hjerter osv. N/S melder og vinder 7♠.
  const solid = [0, 1, 2, 3].map(h => Array.from({ length: 13 }, (_, i) => [h, i + 2]));
  setCards(solid);
  const table = M._malloc(80);
  check(M._dd_table(cards, table) === 1, 'tabel');
  check(M._dd_par(table, 0, 0, out) === 1, 'par');
  check(int(0) === 1510 && int(2) === 7, `par ${int(0)} trin ${int(2)}`);

  console.log(`${checks} tjek, ${errors} fejl`);
  process.exit(errors ? 1 : 0);
});
