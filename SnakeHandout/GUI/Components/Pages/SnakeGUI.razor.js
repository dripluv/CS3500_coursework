// Presentation only. Positions, scores, and lifecycle flags come from C# snapshots.
const arenas = new WeakMap();
const palette = ['#60a5fa', '#f472b6', '#fbbf24', '#a78bfa', '#22d3ee', '#fb923c'];
const controls = new Set(['w', 'a', 's', 'd', 'arrowup', 'arrowdown', 'arrowleft', 'arrowright']);
const duration = 650;
const floorTexture = loadTexture('courtyard-floor-v1.png');
const wallTexture = loadTexture('courtyard-wall-v1.png');
let wallTile = null;

function loadTexture(fileName) {
    const image = new Image();
    image.decoding = 'async';
    image.src = new URL(`../../images/courtyard/${fileName}`, import.meta.url).href;
    return image;
}

// Prepare small reusable textures once; image loading never blocks gameplay.
function floorPattern(state) {
    if (!state.floorPattern && floorTexture.complete && floorTexture.naturalWidth > 0) {
        const tile = document.createElement('canvas');
        tile.width = tile.height = 512;
        tile.getContext('2d').drawImage(floorTexture, 0, 0, 512, 512);
        state.floorPattern = state.context.createPattern(tile, 'repeat');
    }
    return state.floorPattern;
}

function stoneWallTile() {
    if (!wallTile && wallTexture.complete && wallTexture.naturalWidth > 0) {
        wallTile = document.createElement('canvas');
        wallTile.width = wallTile.height = 100;
        const ctx = wallTile.getContext('2d');
        ctx.drawImage(wallTexture, 0, 0, 100, 100);
        ctx.fillStyle = '#ffffff24';
        ctx.fillRect(0, 0, 100, 2);
        ctx.fillRect(0, 0, 2, 100);
        ctx.fillStyle = '#18202138';
        ctx.fillRect(0, 98, 100, 2);
        ctx.fillRect(98, 0, 2, 100);
    }
    return wallTile;
}

export function initialize(canvas, dotNet) {
    dispose(canvas);
    const context = canvas.getContext('2d');
    if (!context) throw new Error('Canvas 2D is unavailable.');
    const onKey = event => {
        if (!controls.has(event.key.toLowerCase()) || event.ctrlKey || event.altKey || event.metaKey) return;
        event.preventDefault();
        if (!event.repeat) dotNet.invokeMethodAsync('HandleKeyPress', event.key).catch(console.debug);
    };
    canvas.addEventListener('keydown', onKey);
    const onClick = () => focus(canvas);
    canvas.addEventListener('pointerdown', onClick);
    arenas.set(canvas, { context, onKey, onClick, particles: [], generation: null, floorPattern: null });
    draw(canvas, null, [], true, 0);
}

export function focus(canvas) { canvas.focus({ preventScroll: true }); }

export function dispose(canvas) {
    const state = arenas.get(canvas);
    if (!state) return;
    canvas.removeEventListener('keydown', state.onKey);
    canvas.removeEventListener('pointerdown', state.onClick);
    arenas.delete(canvas);
}

function snakeColor(id, playerId) {
    return id === playerId ? '#4ade80' : palette[Math.abs(id) % palette.length];
}

// A wrapped body has a jump between opposite edges, not a line through the arena.
// Only skip near-edge jumps; a long ordinary straight segment is still drawn.
function wrapped(a, b, size) {
    const half = size / 2;
    const margin = Math.min(8, size / 10);
    const opposite = (u, v) => Math.abs(u - v) >= size - 2 * margin &&
        Math.min(u, v) <= -half + margin && Math.max(u, v) >= half - margin;
    return opposite(a.X, b.X) || opposite(a.Y, b.Y);
}

function drawSnake(ctx, snake, size, playerId, scale) {
    if (!snake.alive || !snake.body.length) return;
    const color = snakeColor(snake.snake, playerId);
    const head = snake.body[snake.body.length - 1];
    ctx.strokeStyle = color;
    ctx.fillStyle = color;
    ctx.lineWidth = 10;
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';
    ctx.beginPath();
    ctx.moveTo(snake.body[0].X, snake.body[0].Y);
    for (let i = 1; i < snake.body.length; i++) {
        const a = snake.body[i - 1], b = snake.body[i];
        if (wrapped(a, b, size)) ctx.moveTo(b.X, b.Y);
        else ctx.lineTo(b.X, b.Y);
    }
    ctx.stroke();
    // Fill endpoints as well, including isolated points just after wrapping.
    for (const point of [snake.body[0], head]) {
        ctx.beginPath(); ctx.arc(point.X, point.Y, 5, 0, Math.PI * 2); ctx.fill();
    }
    const dx = snake.dir.X, dy = snake.dir.Y;
    ctx.fillStyle = '#0b1620';
    for (const side of [-1, 1]) {
        ctx.beginPath();
        ctx.arc(head.X + dx * 2 - dy * side * 2.1, head.Y + dy * 2 + dx * side * 2.1, 1.2, 0, Math.PI * 2);
        ctx.fill();
    }
    // Keep labels readable at either camera zoom. Canvas text does not interpret HTML.
    ctx.font = `600 ${15 / scale}px system-ui, sans-serif`;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'bottom';
    const label = snake.name;
    ctx.lineWidth = 3 / scale;
    ctx.strokeStyle = '#101820';
    ctx.strokeText(label, head.X, head.Y - 12 / scale);
    ctx.fillStyle = color;
    ctx.fillText(label, head.X, head.Y - 12 / scale);
}

export function draw(canvas, frame, deaths, followPlayer, generation) {
    const state = arenas.get(canvas);
    if (!state) return;
    const ctx = state.context;
    if (state.generation !== generation || !frame) {
        state.particles = [];
        state.generation = generation;
    }
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.fillStyle = '#0b121c';
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    if (!frame) return;

    const { size, playerId, snakes, walls, powerups } = frame;
    const player = snakes.find(s => s.snake === playerId);
    const head = player?.body[player.body.length - 1];
    const viewSize = followPlayer ? Math.min(1000, size) : size;
    const scale = Math.min(canvas.width, canvas.height) / viewSize;
    const limit = (size - viewSize) / 2;
    const clamp = v => Math.max(-limit, Math.min(limit, v));
    const cx = followPlayer && head ? clamp(head.X) : 0;
    const cy = followPlayer && head ? clamp(head.Y) : 0;
    const half = size / 2;
    ctx.save();
    ctx.translate(canvas.width / 2, canvas.height / 2);
    ctx.scale(scale, scale);
    ctx.translate(-cx, -cy);
    ctx.beginPath(); ctx.rect(-half, -half, size, size); ctx.clip();
    const left = Math.max(-half, cx - viewSize / 2), right = Math.min(half, cx + viewSize / 2);
    const top = Math.max(-half, cy - viewSize / 2), bottom = Math.min(half, cy + viewSize / 2);
    // The pattern is anchored to world coordinates, so it follows the camera naturally.
    ctx.fillStyle = floorPattern(state) ?? '#4b5559';
    ctx.fillRect(left, top, right - left, bottom - top);

    // A wall record is a line of 50x50 square tiles, including both endpoints.
    const stone = stoneWallTile();
    for (const wall of walls) {
        const dx = wall.p2.X - wall.p1.X, dy = wall.p2.Y - wall.p1.Y;
        const count = Math.ceil(Math.max(Math.abs(dx), Math.abs(dy)) / 50);
        for (let i = 0; i <= count; i++) {
            const fraction = count === 0 ? 0 : i / count;
            const x = wall.p1.X + dx * fraction, y = wall.p1.Y + dy * fraction;
            if (x < left - 25 || x > right + 25 || y < top - 25 || y > bottom + 25) continue;
            if (stone) {
                ctx.drawImage(stone, x - 25, y - 25, 50, 50);
            } else {
                // Keep walls visible while the texture loads, or if an asset is unavailable.
                ctx.fillStyle = '#969b92'; ctx.fillRect(x - 25, y - 25, 50, 50);
                ctx.strokeStyle = '#616b64'; ctx.lineWidth = 1; ctx.strokeRect(x - 24, y - 24, 48, 48);
            }
        }
    }
    for (const item of powerups) {
        if (item.died) continue;
        ctx.save(); ctx.translate(item.loc.X, item.loc.Y);
        ctx.fillStyle = '#fbbf2430'; ctx.beginPath(); ctx.arc(0, 0, 12, 0, Math.PI * 2); ctx.fill();
        ctx.rotate(Math.PI / 4); ctx.fillStyle = '#fbbf24'; ctx.fillRect(-5.65, -5.65, 11.3, 11.3); ctx.restore();
    }
    for (const snake of snakes) if (snake.snake !== playerId) drawSnake(ctx, snake, size, playerId, scale);
    if (player) drawSnake(ctx, player, size, playerId, scale);

    // Death particles are visual only, driven by retained server notifications.
    const now = performance.now();
    for (const death of deaths) {
        if (death.ageMs >= duration) continue;
        const color = snakeColor(death.id, playerId);
        for (let i = 0; i < 12; i++) {
            const angle = i * Math.PI / 6;
            state.particles.push({ x: death.head.X, y: death.head.Y, dx: Math.cos(angle), dy: Math.sin(angle), color, born: now - death.ageMs });
        }
    }
    state.particles = state.particles.filter(p => now - p.born < duration).slice(-1024);
    for (const p of state.particles) {
        const progress = Math.max(0, (now - p.born) / duration);
        ctx.globalAlpha = 1 - progress; ctx.fillStyle = p.color;
        ctx.beginPath(); ctx.arc(p.x + p.dx * progress * 55, p.y + p.dy * progress * 55, 4 * (1 - progress) + 1, 0, Math.PI * 2); ctx.fill();
    }
    ctx.globalAlpha = 1;
    ctx.restore();
}
