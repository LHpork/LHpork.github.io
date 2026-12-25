import { Battlefield } from '../src/battlefield.js';
const f = new Battlefield('jungle'); f.lay(); let t = ''; for (let x = -64; x <= -14; x += 2) t += `${x}:${f.terrain.heightAt(x, 0).toFixed(1)} `; console.log(t);
