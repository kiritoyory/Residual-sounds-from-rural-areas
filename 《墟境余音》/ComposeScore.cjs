const fs = require("node:fs");
const path = require("node:path");
const directory = path.join(__dirname, "assets", "music");
fs.mkdirSync(directory, { recursive: true });

const rate = 24000;
const tau = 2 * Math.PI;
const cues = [
  ["threshold", 32, 54, 0.4],
  ["depths", 48, 49, 0.0],
  ["presence", 32, 46, 0.85],
];
for (const [title, duration, root, tension] of cues) {
  const frames = duration * rate;
  const wave = Buffer.alloc(44 + frames * 4);
  wave.write("RIFF", 0);
  wave.writeUInt32LE(wave.length - 8, 4);
  wave.write("WAVEfmt ", 8);
  wave.writeUInt32LE(16, 16);
  wave.writeUInt16LE(1, 20);
  wave.writeUInt16LE(2, 22);
  wave.writeUInt32LE(rate, 24);
  wave.writeUInt32LE(rate * 4, 28);
  wave.writeUInt16LE(4, 32);
  wave.writeUInt16LE(16, 34);
  wave.write("data", 36);
  wave.writeUInt32LE(frames * 4, 40);
  const periodic = (hz, time) => Math.sin(tau * Math.round(hz * duration) * time / duration);
  const events = [2, 8.5, 15, 22, 28.5].concat(duration > 32 ? [35, 43] : []);
  for (let i = 0; i < frames; i++) {
    const t = i / rate;
    const cycle = tau * t / duration;
    const breath = 0.72 + 0.19 * Math.sin(3 * cycle) + 0.09 * Math.cos(7 * cycle);
    const low = 0.13 * periodic(root, t) + 0.06 * periodic(root * 2.005, t);
    const strings = 0.075 * periodic(root * 3.023, t) + 0.055 * periodic(root * 4.239, t);
    const strain = 0.065 * tension * periodic(root * 2.116, t);
    const swell = (0.5 + 0.5 * Math.sin(5 * cycle)) ** 5;
    const drum = 0.085 * tension * swell * periodic(root * 0.74, t);
    let bells = 0;
    for (let e = 0; e < events.length; e++) {
      const age = (t - events[e] + duration) % duration;
      if (age > 6) continue;
      const envelope = Math.min(1, age * 6) * Math.exp(-age * 1.28) * Math.min(1, (6 - age) * 2);
      const hz = root * [4.24, 3.02, 5.61, 3.76][e % 4];
      bells += envelope * (0.12 * Math.sin(tau * hz * age) + 0.04 * Math.sin(tau * hz * 2.65 * age));
    }
    for (let ch = 0; ch < 2; ch++) {
      const distant = 0.041 * periodic(root * (ch ? 5.93 : 5.87), t) * (0.55 + 0.45 * Math.cos(2 * cycle + ch));
      const signal = breath * (low + strings + strain + distant) + drum + bells * (ch ? 0.7 : 1);
      wave.writeInt16LE(Math.round(signal * 27000), 44 + i * 4 + ch * 2);
    }
  }
  fs.writeFileSync(path.join(directory, title + ".wav"), wave);
}
