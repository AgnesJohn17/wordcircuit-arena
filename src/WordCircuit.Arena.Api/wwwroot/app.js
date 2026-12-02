'use strict';
const $ = (id) => document.getElementById(id);
let game = null;
let seat = null;
let token = null;
let selectedRow = 5;
let selectedCol = 5;
let socket = null;
let poller = null;
const roomFromUrl = new URLSearchParams(window.location.search).get('room');

function notify(message, good = false) {
  const box = $('feedback');
  box.textContent = message;
  box.className = 'feedback' + (good ? ' good' : '');
}

async function api(path, method = 'GET', body = undefined) {
  const response = await fetch(path, {
    method, headers: { 'Content-Type': 'application/json' },
    ...(body === undefined ? {} : { body: JSON.stringify(body) })
  });
  let data;
  try { data = await response.json(); } catch { throw new Error('Server returned an invalid response.'); }
  if (!response.ok) throw new Error(data.message || data.error || 'Request failed.');
  return data;
}

const storageKey = (id) => `wordcircuit-arena:${id}`;
function remember(id, nextToken, nextSeat) {
  token = nextToken;
  seat = nextSeat;
  localStorage.setItem(storageKey(id), JSON.stringify({ token, seat }));
}
function loadSession(id) {
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey(id)) || 'null');
    if (saved?.token && [0, 1].includes(saved.seat)) {
      token = saved.token; seat = saved.seat;
    }
  } catch { /* Invalid local session: continue as visitor. */ }
}
function visit(id) {
  history.replaceState(null, '', `/?room=${encodeURIComponent(id)}`);
  $('setupPanel').hidden = true;
  $('arenaPanel').hidden = false;
  connect(id);
}

async function createGame() {
  try {
    const created = await api('/api/games', 'POST', { playerName: $('playerName').value.trim() });
    game = created.game;
    remember(game.id, created.token, created.seat);
    visit(game.id); render();
    notify('Room created! Invite a friend or start a practice match.', true);
  } catch (error) { notify(error.message); }
}

async function joinGame() {
  try {
    const joined = await api(`/api/games/${roomFromUrl}/join`, 'POST', { playerName: $('playerName').value.trim() });
    game = joined.game;
    remember(game.id, joined.token, joined.seat);
    visit(game.id); render();
    notify('Joined the arena! Watch the turn indicator to play.', true);
  } catch (error) { notify(error.message); }
}

async function refresh() {
  if (!game?.id) return;
  try { game = await api(`/api/games/${game.id}`); render(); }
  catch (error) { notify(error.message); }
}

function connect(id) {
  if (socket) socket.close();
  if (poller) clearInterval(poller);
  poller = setInterval(refresh, 5000);
  const scheme = location.protocol === 'https:' ? 'wss:' : 'ws:';
  if (location.protocol === 'file:') return;
  socket = new WebSocket(`${scheme}//${location.host}/api/games/${id}/live`);
  $('connectionLabel').textContent = '● CONNECTING';
  socket.addEventListener('open', () => $('connectionLabel').textContent = '● LIVE SYNC');
  socket.addEventListener('message', () => refresh());
  socket.addEventListener('close', () => $('connectionLabel').textContent = '● POLLING');
  socket.addEventListener('error', () => $('connectionLabel').textContent = '● POLLING');
}

function bonus(row, col) {
  if (row === 5 && col === 5) return 'ST';
  if ((row === 0 || row === 10) && (col === 0 || col === 10)) return 'TW';
  if ((row === 1 || row === 9) && (col === 1 || col === 9)) return 'DW';
  if ((row === 2 || row === 8) && (col === 2 || col === 8)) return 'TL';
  if ((row + col) % 7 === 0 && row + col > 0) return 'DL';
  return '';
}

function drawBoard() {
  if (!game) return;
  const element = $('board');
  element.replaceChildren();
  const value = $('wordInput').value.trim().toUpperCase();
  const across = $('direction').value === '0';
  for (let r = 0; r < 11; r++) {
    for (let c = 0; c < 11; c++) {
      const square = document.createElement('button');
      square.type = 'button';
      square.className = 'cell';
      square.setAttribute('role', 'gridcell');
      const premium = bonus(r, c);
      const letter = game.board[r][c];
      if (premium) square.classList.add(premium === 'ST' ? 'start' : premium.toLowerCase());
      if (letter !== '.') { square.textContent = letter.toUpperCase(); square.classList.add('placed'); }
      else if (value.length > 0) {
        const offset = across ? c - selectedCol : r - selectedRow;
        const inLine = across ? r === selectedRow : c === selectedCol;
        if (inLine && offset >= 0 && offset < value.length) {
          square.textContent = value[offset]; square.classList.add('ghost');
        }
      }
      if (selectedRow === r && selectedCol === c) square.classList.add('focus');
      square.setAttribute('aria-label', `Row ${r + 1}, column ${c + 1}: ${letter === '.' ? premium || 'empty' : letter}`);
      square.addEventListener('click', () => { selectedRow = r; selectedCol = c; drawBoard(); updatePosition(); });
      element.append(square);
    }
  }
}
function updatePosition() { $('selectedPosition').textContent = `${String.fromCharCode(65 + selectedCol)}${selectedRow + 1}`; }

function render() {
  if (!game) return;
  $('setupPanel').hidden = true;
  $('arenaPanel').hidden = false;
  $('matchName').textContent = 'ARENA #' + game.id.slice(0, 8).toUpperCase();
  $('p0name').textContent = game.hostName;
  $('p1name').textContent = game.guestName || 'Waiting for challenger';
  $('p0score').replaceChildren(document.createTextNode(String(game.scores[0])));
  $('p1score').replaceChildren(document.createTextNode(String(game.scores[1])));
  for (const e of [$('p0score'), $('p1score')]) { const s = document.createElement('span'); s.textContent = 'PTS'; e.append(s); }
  $('p0').classList.toggle('active', game.nextPlayerIndex === 0 && game.status === 'playing');
  $('p1').classList.toggle('active', game.nextPlayerIndex === 1 && game.status === 'playing');
  let status = game.status === 'waiting' ? 'Waiting for a second player' :
    game.status === 'complete' ? 'Game over · ' + (game.winner === 'Tie' ? 'It’s a tie!' : game.winner + ' wins!') :
    (game.nextPlayerIndex === 0 ? game.hostName : game.guestName) + ' to play';
  $('roomStatus').textContent = status;
  $('turnIndicator').textContent = game.status === 'complete' ? 'MATCH FINISHED' :
    game.status === 'waiting' ? 'AWAITING OPPONENT' :
    seat === game.nextPlayerIndex ? '● YOUR TURN' : '● OPPONENT TURN';
  $('roomPanel').hidden = game.status !== 'waiting';
  $('seatNote').textContent = seat === null ? 'This room is view-only for you.' :
    'You are player ' + (seat + 1) + '. Your secret seat token stays in this browser.';
  const canPlay = game.status === 'playing' && seat === game.nextPlayerIndex && token;
  $('playBtn').disabled = !canPlay;
  $('passBtn').disabled = !canPlay;
  $('botBtn').disabled = seat !== 0;
  $('moveCount').textContent = `${String(game.moves.length).padStart(2, '0')} MOVES`;
  drawBoard(); drawMoves();
}

function drawMoves() {
  const historyList = $('history');
  historyList.replaceChildren();
  if (game.moves.length === 0) { const p = document.createElement('p'); p.className = 'small muted'; p.textContent = 'No moves yet. Claim the centre star!'; historyList.append(p); return; }
  for (const [index, move] of [...game.moves].reverse().entries()) {
    const row = document.createElement('div'); row.className = 'move-row';
    const num = document.createElement('span'); num.className = 'move-number'; num.textContent = '#' + (game.moves.length - index);
    const wrap = document.createElement('div');
    const word = document.createElement('div'); word.className = 'move-word'; word.textContent = move.word;
    const meta = document.createElement('div'); meta.className = 'move-meta';
    meta.textContent = `${move.playerIndex === 0 ? game.hostName : game.guestName} · ${move.direction === 0 ? 'Across' : 'Down'}`;
    wrap.append(word, meta);
    const pts = document.createElement('span'); pts.className = 'move-points'; pts.textContent = '+' + move.points;
    row.append(num, wrap, pts); historyList.append(row);
  }
}

async function makeMove() {
  if (!game || seat === null) return;
  const word = $('wordInput').value.trim();
  if (word.length < 2) return notify('Enter a word of at least two letters.');
  $('playBtn').disabled = true;
  notify('Checking the board...');
  try {
    game = await api(`/api/games/${game.id}/moves`, 'POST',
      { token, word, row: selectedRow, col: selectedCol, direction: Number($('direction').value) });
    $('wordInput').value = '';
    notify('Great play — move recorded!', true); render();
  } catch (error) { notify(error.message); render(); }
}
async function passTurn() {
  if (!game || seat === null) return;
  try {
    game = await api(`/api/games/${game.id}/pass`, 'POST', { token });
    notify('Turn passed.', true); render();
  } catch (error) { notify(error.message); }
}
async function addBot() {
  if (!game || seat !== 0) return;
  try {
    game = await api(`/api/games/${game.id}/bot`, 'POST', { token });
    notify('Arena Bot is ready. Your move!', true); render();
  } catch (error) { notify(error.message); }
}
async function invite() {
  const link = window.location.href;
  try { await navigator.clipboard.writeText(link); notify('Invitation link copied! Open it in a second browser on this host.', true); }
  catch { notify('Share this link: ' + link, true); }
}
async function showLeaderboard() {
  try {
    const entries = await api('/api/leaderboard');
    if (!entries.length) return;
    const area = $('leaderboard'); area.replaceChildren();
    for (const [i, e] of entries.entries()) {
      const row = document.createElement('div'); row.className = 'rank';
      const name = document.createElement('span'); name.textContent = `#${i + 1}  ${e.name}`;
      const wins = document.createElement('strong'); wins.textContent = `${e.wins} WINS`;
      row.append(name, wins); area.append(row);
    }
  } catch { /* Leaderboard is decorative if server unavailable. */ }
}

$('createBtn').addEventListener('click', createGame);
$('joinBtn').addEventListener('click', joinGame);
$('playBtn').addEventListener('click', makeMove);
$('passBtn').addEventListener('click', passTurn);
$('botBtn').addEventListener('click', addBot);
$('inviteBtn').addEventListener('click', invite);
$('wordInput').addEventListener('input', drawBoard);
$('wordInput').addEventListener('keydown', e => { if (e.key === 'Enter') makeMove(); });
$('direction').addEventListener('change', drawBoard);
updatePosition();
showLeaderboard();
if (roomFromUrl && /^[0-9a-f-]{36}$/i.test(roomFromUrl)) {
  loadSession(roomFromUrl);
  api(`/api/games/${roomFromUrl}`).then(next => {
    game = next;
    if (token !== null || next.status !== 'waiting') { visit(roomFromUrl); render(); }
    else { $('joinBtn').hidden = false; $('createBtn').hidden = true; $('joinNote').hidden = false; }
  }).catch(err => notify('Unable to open the invited room: ' + err.message));
}
