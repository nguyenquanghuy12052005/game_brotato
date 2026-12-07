"use strict";

const config = {
  goal: 480, duration: 20, countdown: 3, retryCost: 50, startingCoins: 150,
  gravity: 540, lateFruitGravityMultiplier: 1.35, earlyInterval: 1.36, lateInterval: 1.02,
  comboGap: .25, comboDistance: 220, bombGrace: 1.35, warningTime: 5
};
const fruits = [
  { id:"apple", name:"Táo", points:10, weight:24, size:83, speed:1.00, color:"#ff695e", tone:1.08 },
  { id:"orange", name:"Cam", points:12, weight:22, size:86, speed:1.02, color:"#ffa343", tone:.99 },
  { id:"banana", name:"Chuối", points:14, weight:17, size:105, speed:.94, color:"#ffd96a", tone:1.20 },
  { id:"watermelon", name:"Dưa hấu", points:16, weight:15, size:99, speed:.95, color:"#f64f77", tone:.82 },
  { id:"pineapple", name:"Dứa", points:18, weight:12, size:116, speed:1.05, color:"#efbf54", tone:.93 },
  { id:"strawberry", name:"Dâu tây", points:20, weight:10, size:72, speed:1.09, color:"#fb6472", tone:1.24 }
];
const bomb = { id:"bomb", size:104, speed:1.01, color:"#ff8051" };
const byId = id => document.getElementById(id);
const canvas = byId("field");
const ctx = canvas.getContext("2d");
const width = canvas.width, height = canvas.height;
const sprite = {};
const hud = { score:byId("score"), goal:byId("goal"), progress:byId("progress"),
  clock:byId("clock"), time:byId("time"), balance:byId("balance"), countdown:byId("countdown"),
  combo:byId("combo"), curtain:byId("curtain"), title:byId("dialog-title"), detail:byId("dialog-text"),
  emblem:byId("emblem"), primary:byId("primary"), secondary:byId("secondary"), notice:byId("notice"),
  status:byId("status"), arena:byId("arena"), sound:byId("sound") };
const rand = (min, max) => min + Math.random() * (max - min);
const clamp = (n, min, max) => Math.max(min, Math.min(max, n));

// Wallet adapters use the same contract. A real TrySpend must validate and debit atomically
// and use the transaction ID as its idempotency key.
function trialWallet(initial) {
  let balance = initial;
  const receipts = new Map();
  return {
    getBalance: () => balance,
    trySpend(amount, id) {
      if (receipts.has(id)) return receipts.get(id);
      const ok = Number.isInteger(amount) && amount > 0 && balance >= amount;
      if (ok) balance -= amount;
      const receipt = { id, ok, balance };
      receipts.set(id, receipt);
      return receipt;
    }
  };
}
const wallet = window.fruitSliceWallet ?? trialWallet(config.startingCoins);
let balance = 0, transactionPending = false, retrySequence = 0;
const sessionId = globalThis.crypto?.randomUUID?.() ?? String(Date.now()) + String(Math.random());
let notice = "";

const audioFiles = {
  slice:["slice-1.wav","slice-2.wav","slice-3.wav","slice-4.wav"],
  swing:["swish-1.wav","swish-2.wav","swish-3.wav"],
  toss:["swish-2.wav","swish-4.wav"],
  click:["click.ogg"], count:["count.ogg"], tick:["tick.ogg"], combo:["combo.ogg"],
  coins:["coins.ogg"], win:["win.ogg"], lose:["lose.ogg"],
  explosion:["explosion.wav"], fuse:["fuse.wav"]
};
const soundPool = new Map();
const activeAudio = new Set();
let soundEnabled = true;
const localPreviewClips = new Set(["win.ogg", "lose.ogg", "orchard-loop.ogg"]);
function createAudio(file) {
  if (!localPreviewClips.has(file)) return new Audio("Audio/" + file);
  const audio = new Audio();
  for (const folder of ["Audio/TiengDong/", "Audio/"]) {
    const source = document.createElement("source");
    source.src = folder + file;
    source.type = "audio/ogg";
    audio.append(source);
  }
  return audio;
}
const music = createAudio("orchard-loop.ogg");
music.loop = true;
music.volume = .20;
music.preload = "auto";
let fuseLoop = null;

function effectAudio(cue, volume = .6, rate = 1) {
  if (!soundEnabled || (activeAudio.size >= 11 && !["explosion","win","lose","coins"].includes(cue))) return;
  const choices = audioFiles[cue];
  const file = choices[Math.floor(Math.random() * choices.length)];
  const pool = soundPool.get(file) ?? [];
  let sound = pool.find(voice => voice.paused || voice.ended);
  if (!sound) {
    if (pool.length >= 3) return;
    sound = createAudio(file);
    sound.preload = "auto";
    for (const event of ["ended","pause","error"]) sound.addEventListener(event, () => activeAudio.delete(sound));
    pool.push(sound);
    soundPool.set(file, pool);
  }
  sound.currentTime = 0;
  sound.volume = clamp(volume, 0, 1);
  sound.playbackRate = rate;
  activeAudio.add(sound);
  sound.play().catch(() => activeAudio.delete(sound));
}
function playMusic() {
  if (soundEnabled) music.play().catch(() => {});
}
function updateFuse() {
  if (state === "playing" && soundEnabled && objects.some(o => o.type === bomb && o.y < height)) {
    if (fuseLoop) return;
    fuseLoop = new Audio("Audio/fuse.wav");
    fuseLoop.loop = true;
  fuseLoop.volume = .26;
    fuseLoop.play().catch(() => {});
  } else if (fuseLoop) {
    fuseLoop.pause();
    fuseLoop = null;
  }
}

let state = "ready", score = 0, elapsed = 0, countdown = 0, countdownBeat = 0;
let lastWarning = 0, nextWave = 0, nextBomb = 0, firstBombQueued = false, objects = [], queue = [];
let particles = [], pieces = [], labels = [], trail = [], rings = [];
let flash = 0, shake = 0, previousFrame = 0, gameClock = 0;
let comboCount = 0, comboLast = 0, comboLength = 0, lastCutLength = 0, comboText = "", comboUntil = 0;
let lastSwing = -1000, lastToss = -1000, pointer = null, lastPoint = null;
let failure = "", resultDelay = 0, resultWon = false;

function setBalance(value) {
  balance = value;
  hud.balance.textContent = value + " xu";
}
Promise.resolve().then(() => wallet.getBalance()).then(setBalance).catch(() => {
  hud.balance.textContent = "Không đọc được ví";
});

function updateHud() {
  const remaining = clamp(config.duration - elapsed, 0, config.duration);
  hud.score.textContent = score;
  hud.goal.textContent = config.goal;
  hud.progress.max = config.goal;
  hud.progress.value = Math.min(score, config.goal);
  hud.time.textContent = remaining.toFixed(1).replace(".", ",") + " giây";
  hud.clock.classList.toggle("urgent", state === "playing" && remaining <= config.warningTime);
  hud.combo.textContent = gameClock < comboUntil ? comboText : "";
}
function drawMenu() {
  hud.arena.classList.toggle("running", state === "playing");
  hud.curtain.hidden = !["ready","won","lost","abandoned"].includes(state);
  hud.secondary.hidden = state !== "lost";
  hud.primary.hidden = state === "won" || state === "abandoned";
  hud.emblem.hidden = state === "lost";
  hud.countdown.hidden = state !== "countdown";
  hud.primary.disabled = state === "lost" && (transactionPending || balance < config.retryCost);
  hud.secondary.disabled = transactionPending;
  hud.notice.textContent = notice;
  if (state === "lost") {
    hud.title.textContent = failure === "bomb" ? "Chém trúng bom" : "Hết giờ";
    hud.detail.textContent = "Bạn đạt " + score + " / " + config.goal + " điểm.";
    hud.primary.textContent = transactionPending ? "Đang xác nhận…" : "Chơi lại · " + config.retryCost + " xu";
    if (!notice && balance < config.retryCost) hud.notice.textContent = "Ví thử nghiệm không đủ xu.";
  } else if (state === "won") {
    hud.title.textContent = "Chiến thắng!";
    hud.detail.textContent = "Bạn đạt " + score + " điểm trước khi hết giờ.";
  } else if (state === "abandoned") {
    hud.title.textContent = "Đã từ bỏ";
    hud.detail.textContent = "Lượt chơi đã kết thúc.";
  } else if (state === "ready") {
    hud.detail.textContent = `Giữ chuột trái và kéo qua hoa quả. Chạm mốc ${config.goal} điểm trong ${config.duration} giây.`;
    hud.primary.textContent = "Bắt đầu miễn phí";
  }
  hud.status.textContent = {ready:"Chưa bắt đầu",countdown:"Chuẩn bị",playing:"Đang chơi",
    lost:"Thất bại",won:"Chiến thắng",abandoned:"Đã từ bỏ",ending:"Đang kết thúc"}[state];
  updateHud();
}

function resetStroke() {
  pointer = null;
  lastPoint = null;
  comboCount = 0;
  comboLength = 0;
  lastCutLength = 0;
}
function startRun(message = "") {
  state = "countdown";
  notice = message;
  score = elapsed = 0;
  countdown = config.countdown;
  countdownBeat = config.countdown;
  lastWarning = 0;
  nextWave = .10;
  nextBomb = config.bombGrace;
  firstBombQueued = false;
  lastToss = lastSwing = -1000;
  failure = "";
  resultDelay = comboLast = 0;
  resultWon = false;
  comboText = "";
  comboUntil = 0;
  flash = shake = 0;
  objects = []; queue = []; particles = []; pieces = []; labels = []; trail = []; rings = [];
  resetStroke();
  music.currentTime = 0;
  playMusic();
  effectAudio("count", .55, .95);
  drawMenu();
  hud.countdown.textContent = countdownBeat;
  hud.status.textContent = message || "Chuẩn bị";
}
async function retry() {
  if (state !== "lost" || transactionPending || balance < config.retryCost) return;
  transactionPending = true;
  const id = sessionId + ":retry:" + ++retrySequence;
  drawMenu();
  try {
    const result = await wallet.trySpend(config.retryCost, id);
    if (result?.id !== id || !Number.isSafeInteger(result.balance) || result.balance < 0 || typeof result.ok !== "boolean")
      throw new Error("Invalid payment receipt");
    setBalance(result.balance);
    if (result.ok) {
      startRun("Đã trừ " + config.retryCost + " xu");
      effectAudio("coins", .76);
    } else {
      notice = "Giao dịch bị từ chối. Bạn có thể thử lại.";
    }
  } catch {
    notice = "Chưa xác nhận được giao dịch.";
    // Unknown outcome: do not issue another debit while its status is unclear.
    hud.notice.textContent = notice;
    hud.status.textContent = notice;
    hud.secondary.disabled = false;
    return;
  }
  transactionPending = false;
  drawMenu();
  if (state === "countdown") hud.status.textContent = notice;
}
hud.primary.addEventListener("click", () => {
  if (state === "ready") {
    effectAudio("click", .52);
    startRun();
  } else if (state === "lost") void retry();
});
hud.secondary.addEventListener("click", () => {
  if (state !== "lost") return;
  effectAudio("click", .5);
  state = "abandoned";
  notice = "";
  drawMenu();
});
hud.sound.addEventListener("click", () => {
  soundEnabled = !soundEnabled;
  hud.sound.textContent = soundEnabled ? "Âm thanh bật" : "Âm thanh tắt";
  hud.sound.setAttribute("aria-pressed", String(soundEnabled));
  if (soundEnabled) {
    effectAudio("click", .52);
    if (state === "playing" || state === "countdown") playMusic();
  } else {
    music.pause();
    activeAudio.forEach(sound => sound.pause());
  }
  updateFuse();
});

function weightedFruit() {
  let roll = rand(0, 100);
  for (const type of fruits) {
    roll -= type.weight;
    if (roll < 0) return type;
  }
  return fruits[0];
}
function scheduleWave() {
  const difficulty = clamp(elapsed / config.duration, 0, 1);
  const count = difficulty < .70 ? 2 : 3;
  const occupied = [...objects, ...queue].filter(object => !object.used);
  const bombActive = occupied.find(object => object.type === bomb);
  const lanes = [0,1,2,3,4].filter(lane => lane !== bombActive?.lane);
  const bombEligible = !bombActive && elapsed >= nextBomb && elapsed < config.duration - 1.8;
  for (let i = 0; i < count; i++) {
    const lane = lanes.splice(Math.floor(rand(0, lanes.length)), 1)[0];
    queue.push({ time:elapsed + i * .12, type:weightedFruit(), lane });
  }
  const safeBombLanes = lanes.filter(lane => !occupied.some(object => object.lane === lane));
  if (bombEligible && safeBombLanes.length && (!firstBombQueued || Math.random() < .4 + difficulty * .28 || elapsed - nextBomb > 2)) {
    const lane = safeBombLanes[Math.floor(rand(0, safeBombLanes.length))];
    queue.push({ time:elapsed + .22, type:bomb, lane });
    firstBombQueued = true;
    nextBomb = elapsed + rand(2.5, 3.8) - difficulty * .45;
  }
  queue.sort((a, b) => a.time - b.time);
  nextWave = elapsed + config.earlyInterval + (config.lateInterval - config.earlyInterval) * difficulty + rand(0,.08);
}
function spawn(item) {
  const type = item.type;
  const x = 104 + item.lane * 171 + rand(-14,14);
  const y = height + type.size * .5;
  const targetX = clamp(x + rand(-39,39), 80, width - 80);
  const peak = rand(113,209);
  const difficulty = clamp(elapsed / config.duration, 0, 1);
  const gravity = type === bomb ? config.gravity : config.gravity * (1 + (config.lateFruitGravityMultiplier - 1) * difficulty);
  const speed = Math.sqrt(2 * gravity * (y - peak)) * type.speed;
  const radius = type.id === "banana" ? 29 : type.id === "pineapple" ? 29 : type === bomb ? 36 : type.size * .33;
  objects.push({ type, lane:item.lane, x, y, vx:(targetX - x) * gravity / speed, vy:-speed, gravity,
    angle:rand(-.38,.38), spin:rand(-2.3,2.3), radius });
  if (gameClock - lastToss > .17) {
    lastToss = gameClock;
    effectAudio("toss", .26, rand(.91,1.13));
  }
}

// Find first contact along the whole segment, including when both ends are outside.
function contact(a, b, object) {
  const dx = b.x - a.x, dy = b.y - a.y;
  const bodyOffset = object.type === bomb ? object.type.size * .13 : 0;
  const fx = a.x - object.x + Math.sin(object.angle) * bodyOffset;
  const fy = a.y - object.y - Math.cos(object.angle) * bodyOffset;
  const aa = dx * dx + dy * dy;
  const radius = object.radius + 2;
  const c = fx * fx + fy * fy - radius * radius;
  if (c <= 0) return 0;
  if (aa === 0) return null;
  const bb = fx * dx + fy * dy;
  const determinant = bb * bb - aa * c;
  if (determinant < 0) return null;
  const t = (-bb - Math.sqrt(determinant)) / aa;
  return t >= 0 && t <= 1 ? t : null;
}
function swing(a, b) {
  const distance = Math.hypot(b.x - a.x,b.y - a.y);
  if (distance < 2) return;
  comboLength += distance;
  const fast = distance / Math.max(.009, (b.time - a.time)/1000);
  trail.push({ ...a, end:b, until:gameClock + .12, weight:clamp(fast/210,1.8,7) });
  if (gameClock - lastSwing > .18 && fast > 440) {
    lastSwing = gameClock;
    effectAudio("swing", .43, rand(.94,1.15));
  }
  const hits = [];
  for (const object of objects) {
    if (object.used || object.y - object.radius > height || object.y + object.radius < 0) continue;
    const t = contact(a,b,object);
    if (t !== null) hits.push({object,t});
  }
  hits.sort((first,second) => first.t - second.t || Number(second.object.type === bomb) - Number(first.object.type === bomb));
  const baseLength = comboLength - distance;
  for (const {object,t} of hits) {
    if (state !== "playing") break;
    object.used = true;
    if (object.type === bomb) {
      detonate(object);
      finish(false,"bomb");
      break;
    }
    slice(object, Math.atan2(b.y-a.y,b.x-a.x), baseLength + distance * t);
  }
}
function slice(object, angle, strokeLength) {
  const {x,y,type} = object;
  if (gameClock - comboLast > config.comboGap || strokeLength - lastCutLength > config.comboDistance) comboCount = 0;
  comboCount++;
  comboLast = gameClock;
  lastCutLength = strokeLength;
  const bonus = comboCount >= 2 ? Math.min(4 * (comboCount - 1),16) : 0;
  score += type.points + bonus;
  labels.push({x,y:y-12,text:"+" + (type.points + bonus), life:.80, max:.80, color:bonus ? "#ecff97" : type.color});
  if (bonus) {
    comboText = "COMBO ×" + comboCount + "  +" + bonus;
    comboUntil = gameClock + .67;
    effectAudio("combo", .55, Math.min(1.42,1 + (comboCount - 2) * .12));
  }
  const impulse = {x:-Math.sin(angle), y:Math.cos(angle)};
  for (const side of [-1,1]) {
    pieces.push({img:sprite[type.id+"-"+(side < 0 ? 1 : 2)],x:x+impulse.x*side*8,y:y+impulse.y*side*8,
      vx:object.vx*.25+impulse.x*side*106, vy:object.vy*.18+impulse.y*side*90-40,
      size:type.size*(type.id === "banana" ? .70 : .88), a:object.angle, spin:side*3.2, life:1.1});
  }
  burst(x,y,type.color,20,190,.52,"juice");
  rings.push({x,y,life:.24,max:.24,range:56,color:type.color});
  effectAudio("slice",.78,type.tone * rand(.94,1.08));
  if (score >= config.goal) finish(true);
}
function detonate({x,y}) {
  for (const color of ["#fff6ad","#ff983e","#eb533b"]) burst(x,y,color,19,295,.65,"spark");
  burst(x,y,"#838477",20,96,1,"smoke");
  rings.push({x,y,life:.56,max:.56,range:210,color:"#ffaf57"});
  flash = .40;
  shake = .54;
  effectAudio("explosion",.95);
}
function finish(won, cause = "") {
  if (state !== "playing") return;
  failure = cause;
  state = "ending";
  resultWon = won;
  resultDelay = cause === "bomb" ? .78 : won ? .48 : .34;
  resetStroke();
  queue = [];
  objects = [];
  music.pause();
  updateFuse();
  if (won) {
    for (const x of [width*.19,width*.81]) burst(x,height*.48,"#ddff77",32,230,.92,"spark");
    flash = .19;
    effectAudio("win",.78);
  } else if (cause !== "bomb") effectAudio("lose",.78);
  drawMenu();
}
function burst(x,y,color,n,force,length,kind) {
  for (let i = 0; i < n; i++) {
    const ang = rand(0,Math.PI*2), speed = rand(force*.23,force), life = rand(length*.44,length);
    particles.push({x,y,vx:Math.cos(ang)*speed,vy:Math.sin(ang)*speed-22,
      life,max:life,size:kind==="smoke"?rand(8,19):rand(2,5),color,kind});
  }
}

function canvasPoint(event) {
  const rect = canvas.getBoundingClientRect();
  return {x:(event.clientX-rect.left)*width/rect.width,y:(event.clientY-rect.top)*height/rect.height,time:event.timeStamp};
}
canvas.addEventListener("pointerdown", event => {
  if (state !== "playing" || pointer !== null || event.button !== 0) return;
  event.preventDefault();
  pointer = event.pointerId;
  canvas.setPointerCapture(pointer);
  comboCount = comboLength = lastCutLength = 0;
  lastPoint = canvasPoint(event);
});
canvas.addEventListener("pointermove", event => {
  if (event.pointerId !== pointer || state !== "playing") return;
  if (event.pointerType === "mouse" && !(event.buttons & 1)) { resetStroke(); return; }
  const samples = event.getCoalescedEvents?.() ?? [];
  for (const sample of samples.length ? samples : [event]) {
    const point = canvasPoint(sample);
    if (lastPoint && state === "playing") swing(lastPoint,point);
    if (state !== "playing") break;
    if (!lastPoint || Math.hypot(point.x-lastPoint.x,point.y-lastPoint.y) >= 2) lastPoint = point;
  }
});
for (const name of ["pointerup","pointercancel","lostpointercapture"]) canvas.addEventListener(name, event => {
  if (event.pointerId === pointer) {
    if (name === "pointerup" && state === "playing" && lastPoint) swing(lastPoint,canvasPoint(event));
    resetStroke();
  }
});
window.addEventListener("blur", resetStroke);
document.addEventListener("visibilitychange", () => {
  resetStroke();
  previousFrame = 0;
  if (document.hidden) { music.pause(); if (fuseLoop) { fuseLoop.pause(); fuseLoop = null; } }
  else if (state === "playing" || state === "countdown") playMusic();
});

const backdrop = new Image();
backdrop.src = "Sprites/forest.jpg";
for (const type of [...fruits,bomb]) {
  for (const suffix of type === bomb ? [""] : ["","-1","-2"]) {
    const name = type.id + suffix;
    sprite[name] = new Image();
    sprite[name].src = "Sprites/" + name + ".png";
  }
}
for (const {id,name,points} of fruits) {
  const row = document.createElement("li");
  const img = document.createElement("img"); img.src = "Sprites/" + id + ".png"; img.alt = "";
  const text = document.createElement("span"); text.textContent = name;
  const value = document.createElement("b"); value.textContent = "+" + points;
  row.append(img,text,value);
  byId("fruits").append(row);
}

function paintImage(img,size) {
  if (img?.complete && img.naturalWidth) ctx.drawImage(img,-size/2,-size/2,size,size);
}
function draw() {
  ctx.clearRect(0,0,width,height);
  ctx.fillStyle = "#243927";
  ctx.fillRect(0,0,width,height);
  ctx.save();
  if (shake > 0) ctx.translate(rand(-10,10)*shake*2,rand(-8,8)*shake*2);
  ctx.imageSmoothingEnabled = true;
  if (backdrop.complete && backdrop.naturalWidth) ctx.drawImage(backdrop,-10,-10,width+20,height+20);
  const light = ctx.createRadialGradient(width*.52,height*.43,25,width*.5,height*.45,width*.62);
  light.addColorStop(0,"#e7ef9e0b"); light.addColorStop(.63,"#0e1c1260"); light.addColorStop(1,"#070e0ae0");
  ctx.fillStyle = light; ctx.fillRect(-15,-15,width+30,height+30);
  ctx.imageSmoothingQuality = "high";
  for (const object of objects) {
    if (object.used) continue;
    ctx.save();
    ctx.translate(object.x,object.y); ctx.rotate(object.angle);
    paintImage(sprite[object.type.id],object.type.size);
    if (object.type === bomb) {
      const pulse = 3 + Math.abs(Math.sin(gameClock*35))*4;
      const x = object.type.size*.33, y = -object.type.size*.31;
      const spark = ctx.createRadialGradient(x,y,1,x,y,pulse*3);
      spark.addColorStop(0,"#fff6bc"); spark.addColorStop(.34,"#ffaf39"); spark.addColorStop(1,"#ff531700");
      ctx.fillStyle = spark; ctx.fillRect(x-pulse*3,y-pulse*3,pulse*6,pulse*6);
    }
    ctx.restore();
    if (object.type === bomb && object.y < height-18) {
      const y = Math.max(24,object.y - object.type.size * .49 - 7);
      ctx.fillStyle = "#29130de8";
      ctx.fillRect(object.x-22,y-10,44,19);
      ctx.font = "900 12px system-ui"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
      ctx.fillStyle = "#ffd2a0"; ctx.fillText("BOM",object.x,y);
      ctx.textBaseline = "alphabetic";
    }
  }
  for (const piece of pieces) {
    ctx.save(); ctx.globalAlpha = Math.min(1,piece.life*4);
    ctx.translate(piece.x,piece.y); ctx.rotate(piece.a); paintImage(piece.img,piece.size); ctx.restore();
  }
  for (const ring of rings) {
    ctx.globalAlpha = ring.life/ring.max*.75;
    ctx.beginPath(); ctx.arc(ring.x,ring.y,4+(1-ring.life/ring.max)*ring.range,0,Math.PI*2);
    ctx.lineWidth = ring.range > 100 ? 6 : 2;
    ctx.strokeStyle = ring.color; ctx.stroke();
  }
  for (const particle of particles) {
    ctx.globalAlpha = particle.life/particle.max;
    ctx.fillStyle = particle.color;
    if (particle.kind === "smoke") {
      ctx.beginPath(); ctx.arc(particle.x,particle.y,particle.size*(2-particle.life/particle.max),0,Math.PI*2); ctx.fill();
    } else ctx.fillRect(particle.x,particle.y,particle.size,particle.size);
  }
  ctx.globalAlpha = 1;
  ctx.lineCap = "round";
  for (const line of trail) {
    const opacity = clamp((line.until-gameClock)/.12,0,1);
    if (!opacity) continue;
    ctx.beginPath(); ctx.moveTo(line.x,line.y); ctx.lineTo(line.end.x,line.end.y);
    ctx.globalAlpha = opacity*.42; ctx.lineWidth = line.weight*2.2;
    ctx.strokeStyle = "#b4ff89"; ctx.stroke();
    ctx.globalAlpha = opacity; ctx.lineWidth = line.weight*.59;
    ctx.strokeStyle = "#fffbdc"; ctx.stroke();
  }
  ctx.font = "900 27px system-ui"; ctx.textAlign = "center";
  for (const label of labels) {
    ctx.globalAlpha = Math.min(1,label.life*4);
    ctx.strokeStyle = "#142114"; ctx.lineWidth = 4;
    ctx.strokeText(label.text,label.x,label.y);
    ctx.fillStyle = label.color; ctx.fillText(label.text,label.x,label.y);
  }
  ctx.restore();
  if (flash > 0) {
    ctx.fillStyle = resultWon ? "rgba(213,248,114,"+flash+")" : "rgba(255,199,112,"+flash+")";
    ctx.fillRect(0,0,width,height);
  }
}

function update(dt) {
  gameClock += dt;
  if (state === "countdown") {
    countdown -= dt;
    const beat = Math.ceil(countdown);
    if (beat > 0 && beat !== countdownBeat) {
      countdownBeat = beat; hud.countdown.textContent = beat; effectAudio("count",.53,1.06);
    }
    if (countdown <= 0) {
      state = "playing"; drawMenu(); effectAudio("count",.65,1.35);
    }
  } else if (state === "playing") {
    elapsed = Math.min(config.duration,elapsed + dt);
    if (elapsed >= config.duration) finish(false,"time");
    if (state === "playing") {
      if (elapsed >= nextWave) scheduleWave();
      while (queue[0] && elapsed >= queue[0].time) spawn(queue.shift());
      for (const object of objects) {
        object.x += object.vx*dt; object.y += object.vy*dt + .5*object.gravity*dt*dt;
        object.vy += object.gravity*dt; object.angle += object.spin*dt;
      }
      objects = objects.filter(o => !o.used && !(o.vy > 0 && o.y > height + o.type.size));
      const warning = Math.ceil(config.duration-elapsed);
      if (warning > 0 && warning <= config.warningTime && warning !== lastWarning) {
        lastWarning = warning; effectAudio("tick",.5,1 + (.06*(5-warning)));
      }
      updateFuse();
    }
  } else if (state === "ending") {
    resultDelay -= dt;
    if (resultDelay <= 0) {
      state = resultWon ? "won" : "lost";
      if (failure === "bomb") effectAudio("lose",.57);
      drawMenu();
    }
  }
  for (const piece of pieces) {
    piece.x += piece.vx*dt; piece.y += piece.vy*dt; piece.vy += 395*dt;
    piece.a += piece.spin*dt; piece.life -= dt;
  }
  for (const particle of particles) {
    particle.x += particle.vx*dt; particle.y += particle.vy*dt;
    particle.vy += (particle.kind === "smoke" ? -12 : 275)*dt; particle.life -= dt;
  }
  for (const label of labels) { label.y -= 56*dt; label.life -= dt; }
  for (const ring of rings) ring.life -= dt;
  particles = particles.filter(p => p.life > 0);
  pieces = pieces.filter(p => p.life > 0);
  labels = labels.filter(p => p.life > 0);
  rings = rings.filter(p => p.life > 0);
  trail = trail.filter(p => p.until > gameClock);
  flash = Math.max(0,flash-dt*1.4);
  shake = Math.max(0,shake-dt);
}
function frame(now) {
  let budget = previousFrame ? Math.min(.20,(now-previousFrame)/1000) : 0;
  previousFrame = now;
  while (budget > 0) { const dt = Math.min(.016,budget); update(dt); budget -= dt; }
  updateHud();
  draw();
  requestAnimationFrame(frame);
}
drawMenu();
requestAnimationFrame(frame);
