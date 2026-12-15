const canvas = document.getElementById("gameCanvas");
const ctx = canvas.getContext("2d");
const choicePanel = document.getElementById("choicePanel");
const dialogue = document.getElementById("dialogue");
const pausePanel = document.getElementById("pausePanel");
const endingPanel = document.getElementById("endingPanel");

const VIEW_W = 1280;
const VIEW_H = 720;
const WORLD_W = 5000;
const sceneFiles = [
  "assets/scenes/shell-corridor.jpg",
  "assets/scenes/dream-marsh.jpg",
  "assets/scenes/eclipsed-library.jpg",
  "assets/scenes/abyssal-rift.jpg",
  "assets/scenes/echo-sanctum.jpg"
];
const actorFiles = {
  aether:"assets/actors/aether.png",
  irene:"assets/actors/irene.png",
  "book-warden":"assets/actors/book-warden.png",
  "lost-wanderer":"assets/actors/lost-wanderer.png",
  "mute-priest":"assets/actors/mute-priest.png",
  "light-echo":"assets/actors/light-echo.png",
  "distorted-scholar":"assets/actors/distorted-scholar.png",
  "dream-warden":"assets/actors/dream-warden.png",
  "final-priest":"assets/actors/final-priest.png"
};
function loadImageAsset(source){
  const image=new Image();
  image.onerror=()=>console.error(`无法加载游戏素材：${source}`);
  image.src=source;
  return image;
}
const sceneImages=sceneFiles.map(loadImageAsset);
const actorImages=Object.fromEntries(Object.entries(actorFiles).map(([key,source])=>[key,loadImageAsset(source)]));

let character = "aether";
let started = false;
let paused = false;
let lastTime = 0;
let elapsed = 0;
let cameraX = 0;
let dialogueLines = [];
let dialogueOpen = false;
let endingPending = false;
let keys = {};

const state = { body:100, mind:100, bodyDeaths:0, mindDeaths:0, manuscripts:0, senseTimer:0 };
const player = { x:160, y:490, w:50, h:104, vx:0, vy:0, facing:1, grounded:false, invulnerable:0, abilityCooldown:0, jumpTime:0, landingTime:0 };

const platforms = [
  {x:0,y:610,w:700,h:110},
  {x:820,y:610,w:820,h:110},
  {x:1720,y:610,w:780,h:110},
  {x:2600,y:610,w:880,h:110},
  {x:3600,y:610,w:1400,h:110},
  {x:300,y:510,w:190,h:18},
  {x:560,y:430,w:210,h:18},
  {x:780,y:350,w:160,h:18},
  {x:960,y:410,w:150,h:18},
  {x:740,y:535,w:140,h:18},
  {x:990,y:490,w:190,h:18},
  {x:1190,y:410,w:220,h:18},
  {x:1390,y:330,w:160,h:18},
  {x:1470,y:510,w:230,h:18},
  {x:1710,y:450,w:190,h:18},
  {x:1810,y:350,w:160,h:18},
  {x:1950,y:380,w:220,h:18},
  {x:2200,y:300,w:190,h:18},
  {x:2180,y:500,w:210,h:18},
  {x:2400,y:400,w:170,h:18},
  {x:2440,y:540,w:190,h:18},
  {x:2690,y:490,w:200,h:18},
  {x:2770,y:340,w:170,h:18},
  {x:2900,y:410,w:190,h:18},
  {x:3100,y:320,w:170,h:18},
  {x:3100,y:505,w:200,h:18},
  {x:3320,y:430,w:220,h:18},
  {x:3500,y:340,w:170,h:18},
  {x:3560,y:520,w:210,h:18},
  {x:3800,y:450,w:210,h:18},
  {x:3930,y:340,w:170,h:18},
  {x:4050,y:390,w:230,h:18},
  {x:4220,y:290,w:180,h:18},
  {x:4300,y:500,w:220,h:18},
  {x:4480,y:370,w:170,h:18},
  {x:4580,y:440,w:190,h:18}
];
const movingPlatforms = [
  {x:1115,y:350,w:70,h:16,moving:true,baseY:350,amplitude:38,rate:1.05,phase:0,material:"moss"},
  {x:2970,y:270,w:110,h:16,moving:true,baseY:270,amplitude:38,rate:.8,phase:1.4,material:"rift"},
  {x:4405,y:330,w:70,h:16,moving:true,baseY:330,amplitude:30,rate:1.1,phase:3,material:"stone"}
];
const hiddenPlatforms = [
  {x:1720,y:300,w:130,h:15,hidden:true},
  {x:1855,y:250,w:125,h:15,hidden:true},
  {x:3170,y:255,w:140,h:15,hidden:true},
  {x:3315,y:205,w:130,h:15,hidden:true}
];
platforms.push(...movingPlatforms,...hiddenPlatforms);

const items = [
  {x:610,y:380,w:18,h:30,kind:"manuscript",got:false},
  {x:830,y:300,w:16,h:24,kind:"fragment",got:false},
  {x:1040,y:450,w:16,h:24,kind:"fragment",got:false},
  {x:1440,y:280,w:18,h:30,kind:"manuscript",got:false},
  {x:1580,y:470,w:16,h:24,kind:"fragment",got:false},
  {x:2050,y:330,w:18,h:30,kind:"manuscript",got:false},
  {x:2260,y:250,w:16,h:24,kind:"fragment",got:false},
  {x:2770,y:440,w:16,h:24,kind:"fragment",got:false},
  {x:3150,y:270,w:18,h:30,kind:"manuscript",got:false},
  {x:3400,y:380,w:18,h:30,kind:"manuscript",got:false},
  {x:4120,y:340,w:16,h:24,kind:"fragment",got:false},
  {x:4270,y:240,w:18,h:30,kind:"manuscript",got:false},
  {x:4640,y:390,w:18,h:30,kind:"manuscript",got:false},
  {x:1900,y:210,w:18,h:30,kind:"fragment",got:false,hidden:true},
  {x:3370,y:165,w:18,h:30,kind:"manuscript",got:false,hidden:true}
];

const anchor = {x:4820,y:494,w:46,h:116};
const bosses = [
  {name:"畸变学者残响",image:"distorted-scholar",homeX:2110,x:2110,y:450,w:112,h:160,minX:2010,maxX:2320,vx:42,hp:3,maxHp:3,alive:true},
  {name:"幻梦巡守",image:"dream-warden",homeX:3160,x:3160,y:450,w:120,h:160,minX:3040,maxX:3390,vx:-42,hp:3,maxHp:3,alive:true},
  {name:"终焉畸变祭司",image:"final-priest",homeX:4360,x:4360,y:430,w:128,h:180,minX:4260,maxX:4590,vx:36,hp:4,maxHp:4,alive:true}
];
const echoes = [
  {
    x:640,y:610,image:"book-warden",name:"残书守灵",
    dialogue:{
      aether:[["残书守灵","残页并非全是过去。有些字，正在等未来的人读。"],["艾瑟","那我会把它们带到尚未写下的明天。"]],
      irene:[["残书守灵","你在找的声音，也许一直藏在你不敢读完的那一页。"],["伊琳","那就请你替我守住它，直到我想起来。"]]
    }
  },
  {
    x:1510,y:610,image:"lost-wanderer",name:"迷途巡视者",
    dialogue:{
      aether:[["迷途巡视者","泥沼会记住每一个人的脚步，却从不记得他们为何离开。"],["艾瑟","这片水面下有另一条路。"]],
      irene:[["迷途巡视者","你不是来寻物的。你在寻一个已经陌生的影子。"],["伊琳","影子……它刚才离开这里了吗？"]]
    }
  },
  {
    x:2470,y:610,image:"mute-priest",name:"失语祭司",
    dialogue:{
      aether:[["失语祭司","两份执念被写进仪式，第三份却被藏进沉默。"],["艾瑟","原来空白也是记录的一部分。"]],
      irene:[["失语祭司","若你能听见我，便说明你曾经来过。"],["伊琳","我不记得你，但我记得这份难过。"]]
    }
  },
  {
    x:4160,y:610,image:"light-echo",name:"净光残影",
    dialogue:{
      aether:[["净光残影","仪式的终点并非复原，而是允许残缺继续存在。"],["艾瑟","我会把这个答案留给后来者。"]],
      irene:[["净光残影","你已经走到这里。剩下的路，要由你自己选择。"],["伊琳","这一次，我不想再把自己遗忘。"]]
    }
  }
];
const zoneNames=["灰壳回廊","浸梦沼地","星蚀藏书窟","无渊裂隙","回响圣殿"];
const zoneBounds=[0,900,1900,2900,3900,5000];
const speakerPortraits={
  "艾瑟":"aether",
  "伊琳":"irene",
  "残书守灵":"book-warden",
  "迷途巡视者":"lost-wanderer",
  "失语祭司":"mute-priest",
  "净光残影":"light-echo",
  "畸变学者残响":"distorted-scholar",
  "幻梦巡守":"dream-warden",
  "终焉畸变祭司":"final-priest",
  "残书低语":"book-warden",
  "断续记录":"mute-priest",
  "遥远回声":"light-echo",
  "残页":"mute-priest",
  "残响":"final-priest"
};
const hazards=[
  {x:870,y:596,w:52,h:14,style:"thorn"},
  {x:1630,y:596,w:60,h:14,style:"root"},
  {x:2530,y:596,w:58,h:14,style:"crystal"},
  {x:3490,y:596,w:58,h:14,style:"rift"},
  {x:4430,y:596,w:52,h:14,style:"thorn"}
];
const traps=[
  {kind:"tentacle",x:1050,floor:610,w:72,period:5.4,warning:1.45,active:1.1,phase:0},
  {kind:"spores",x:1380,y:465,w:120,h:120,period:6.2,warning:1.35,active:2.1,phase:2.4},
  {kind:"eye-beam",x:2330,y:210,w:30,h:360,period:6.4,warning:1.5,active:1.15,phase:.5},
  {kind:"falling-rock",x:3385,startY:125,landingY:485,w:78,h:66,period:5.6,warning:1.3,fallDuration:1.1,impact:0.5,phase:0},
  {kind:"singularity",x:3770,y:365,radius:160,core:48,period:6.8,warning:1.5,active:2.6,phase:.8},
  {kind:"ritual-sigil",x:4650,floor:610,radius:76,period:5.3,warning:1.35,active:1.15,phase:0}
];

document.getElementById("chooseAether").addEventListener("click",()=>start("aether"));
document.getElementById("chooseIrene").addEventListener("click",()=>start("irene"));
document.getElementById("menuButton").addEventListener("click",togglePause);
document.getElementById("resumeButton").addEventListener("click",togglePause);
document.getElementById("returnButton").addEventListener("click",()=>{
  paused=false; started=false; pausePanel.hidden=true;
  choicePanel.classList.remove("hidden");
});
document.getElementById("againButton").addEventListener("click",()=>{
  endingPanel.hidden=true;
  choicePanel.classList.remove("hidden");
});

window.addEventListener("keydown",(event)=>{
  if (event.code==="Escape"){ togglePause(); return; }
  if (dialogueOpen){
    if (event.code==="KeyJ" || event.code==="Enter") advanceDialogue();
    return;
  }
  keys[event.code]=true;
  if (started && !paused && event.code==="KeyJ") interact();
  if (started && !paused && (event.code==="Space" || event.code==="KeyW" || event.code==="ArrowUp") && player.grounded){
    player.vy=character==="irene"?-630:-610;
    player.grounded=false;
    player.jumpTime=0;
    player.landingTime=0;
  }
  if (started && !paused && event.code==="KeyK") useAbility();
});
window.addEventListener("keyup",(event)=>{ keys[event.code]=false; });

function start(type){
  character=type;
  started=true;
  paused=false;
  reset();
  choicePanel.classList.add("hidden");
  document.getElementById("characterName").textContent=type==="aether"?"艾瑟 · 观测学者":"伊琳 · 迷途旅人";
  document.getElementById("characterSigil").style.background=type==="aether"?"#91aebe":"#aaa1c4";
  showDialogue(type==="aether"
    ? [["艾瑟","记录指引我来到这片遗失之地。前方若有残页，我必须读取。"]]
    : [["伊琳","我不记得来路，只知道这里有我缺失的东西。"]]);
  lastTime=performance.now();
  requestAnimationFrame(loop);
}

function reset(){
  state.body=100; state.mind=100;
  state.bodyDeaths=0;state.mindDeaths=0;state.manuscripts=0;
  state.senseTimer=0;
  elapsed=0;
  player.x=160; player.y=490; player.vx=0; player.vy=0; player.grounded=false;
  player.invulnerable=0; player.abilityCooldown=0;
  player.jumpTime=0; player.landingTime=0;
  cameraX=0;
  bosses.forEach(boss=>{
    boss.x=boss.homeX;
    boss.hp=boss.maxHp;
    boss.alive=true;
  });
  items.forEach(item=>item.got=false);
  echoes.forEach(e=>e.contact=false);
  document.getElementById("areaLabel").textContent=zoneNames[0];
  document.getElementById("objective").textContent="抵达前方的稳定锚点";
  document.getElementById("bossPanel").hidden=true;
  endingPanel.hidden=true;
  updateMeters();
}

function togglePause(){
  if(!started)return;
  paused=!paused;
  pausePanel.hidden=!paused;
  if(!paused){ lastTime=performance.now(); requestAnimationFrame(loop); }
}

function showDialogue(lines){
  dialogueLines=lines.slice();
  dialogueOpen=true;
  dialogue.hidden=false;
  advanceDialogue();
}
function advanceDialogue(){
  if(!dialogueLines.length){
    dialogueOpen=false; dialogue.hidden=true;
    if(endingPending){
      endingPending=false;
      document.getElementById("endingText").textContent=state.manuscripts>0
        ?"你在残页间拾起一段陌生的记录。回廊尽头，仍有更深的回声等待被听见。"
        :"你带着未解的疑问离开回廊。某处似乎还有另一段路尚未展开。";
      endingPanel.hidden=false;
    }
    return;
  }
  const line=dialogueLines.shift();
  document.getElementById("dialogueSpeaker").textContent=line[0];
  document.getElementById("dialogueText").textContent=line[1];
  const portrait=document.getElementById("dialoguePortrait");
  const portraitKey=speakerPortraits[line[0]];
  if(portraitKey){
    portrait.src=actorFiles[portraitKey];
    portrait.alt=line[0];
    portrait.hidden=false;
    dialogue.classList.add("with-portrait");
  }else{
    portrait.hidden=true;
    dialogue.classList.remove("with-portrait");
  }
}

function updateMeters(){
  document.getElementById("bodyMeter").style.width=state.body+"%";
  document.getElementById("mindMeter").style.width=state.mind+"%";
}

function updateBossHud(){
  const boss=bosses.find(candidate=>candidate.alive&&Math.abs(player.x-(candidate.x+candidate.w/2))<520);
  const panel=document.getElementById("bossPanel");
  panel.hidden=!boss;
  if(!boss)return;
  document.getElementById("bossName").textContent=boss.name;
  document.getElementById("bossMeter").style.width=(boss.hp/boss.maxHp*100)+"%";
}

function useAbility(){
  if(player.abilityCooldown>0)return;
  if(character==="aether"){
    state.mind=Math.max(0,state.mind-8);
    state.senseTimer=7;
  }else{
    player.vx=player.facing*(player.grounded?500:420);
    player.invulnerable=.5;
    state.senseTimer=4;
  }
  player.abilityCooldown=2.8;
  updateMeters();
}

function interact(){
  for(const e of echoes){
    if(Math.abs(player.x-e.x)<90){
      triggerEcho(e);
      break;
    }
  }
}

function triggerEcho(e){
  state.senseTimer=Math.max(state.senseTimer,5);
  state.mind=Math.min(100,state.mind+(character==="aether"?8:12));
  e.contact=true;
  showDialogue(e.dialogue[character]);
  updateMeters();
}

function overlap(a,b){
  return a.x<b.x+b.w && a.x+a.w>b.x && a.y<b.y+b.h && a.y+a.h>b.y;
}

function trapState(trap){
  const time=(elapsed+trap.phase)%trap.period;
  if(time<trap.warning)return {phase:"warning",progress:time/trap.warning};
  const activeTime=time-trap.warning;
  if(trap.kind==="falling-rock"){
    if(activeTime<trap.fallDuration)return {phase:"falling",progress:activeTime/trap.fallDuration};
    if(activeTime<trap.fallDuration+trap.impact)return {phase:"impact",progress:(activeTime-trap.fallDuration)/trap.impact};
  }else if(activeTime<trap.active){
    return {phase:"active",progress:activeTime/trap.active};
  }
  return {phase:"idle",progress:0};
}

function updateTraps(){
  traps.forEach(trap=>{
    const phase=trapState(trap).phase;
    if(phase==="idle"||phase==="warning")return;
    if(trap.kind==="tentacle"&&phase==="active"){
      if(overlap(player,{x:trap.x-8,y:trap.floor-160,w:trap.w+16,h:160}))damage(16);
    }else if(trap.kind==="spores"&&phase==="active"){
      if(overlap(player,{x:trap.x-18,y:trap.y-18,w:trap.w+36,h:trap.h+18}))damage(8);
    }else if(trap.kind==="eye-beam"&&phase==="active"){
      if(overlap(player,{x:trap.x+12,y:trap.y,w:6,h:trap.h}))damage(18);
    }else if(trap.kind==="falling-rock"){
      const rockY=trap.startY+(trap.landingY-trap.startY)*trapState(trap).progress;
      if(phase==="falling"&&overlap(player,{x:trap.x,y:rockY,w:trap.w,h:trap.h}))damage(24);
      if(phase==="impact"&&player.x+player.w>trap.x-45&&player.x<trap.x+trap.w+45&&player.y+player.h>trap.landingY-10)damage(16);
    }else if(trap.kind==="singularity"&&phase==="active"){
      const distance=trap.x-(player.x+player.w/2);
      if(Math.abs(distance)<trap.radius){
        player.vx+=Math.sign(distance)*Math.max(0,1-Math.abs(distance)/trap.radius)*55;
        if(Math.abs(distance)<trap.core&&Math.abs(player.y+player.h/2-trap.y)<trap.core)damage(20);
      }
    }else if(trap.kind==="ritual-sigil"&&phase==="active"){
      if(Math.abs(player.x+player.w/2-trap.x)<trap.radius&&player.y+player.h>trap.floor-28)damage(20);
    }
  });
}

function damage(amount){
  if(player.invulnerable>0)return;
  state.body=Math.max(0,state.body-amount);
  player.invulnerable=.9;
  if(state.body===0){
    state.bodyDeaths++;
    state.body=100;
    player.x=160; player.y=490;
  }
  updateMeters();
}

function update(dt){
  elapsed+=dt;
  player.abilityCooldown=Math.max(0,player.abilityCooldown-dt);
  player.invulnerable=Math.max(0,player.invulnerable-dt);
  player.landingTime=Math.max(0,player.landingTime-dt);
  player.jumpTime+=dt;
  state.senseTimer=Math.max(0,state.senseTimer-dt);
  echoes.forEach(e=>{
    e.near=Math.abs(player.x-e.x)<115;
    if(Math.abs(player.x-e.x)>120)e.contact=false;
    const contactBox={x:e.x-34,y:e.y-112,w:68,h:112};
    if(!dialogueOpen&&!e.contact&&overlap(player,contactBox))triggerEcho(e);
  });

  if(dialogueOpen)return;

  movingPlatforms.forEach(p=>{
    p.previousY=p.y;
    p.y=p.baseY+Math.sin(elapsed*p.rate+p.phase)*p.amplitude;
    if(player.grounded&&player.x+player.w>p.x&&player.x<p.x+p.w&&Math.abs(player.y+player.h-p.previousY)<4){
      player.y+=p.y-p.previousY;
    }
  });

  const left=keys.KeyA||keys.ArrowLeft;
  const right=keys.KeyD||keys.ArrowRight;
  const speed=character==="irene"?260:240;
  if(left){player.vx-=speed*6*dt;player.facing=-1;}
  if(right){player.vx+=speed*6*dt;player.facing=1;}
  if(!left&&!right)player.vx*=Math.pow(.004,dt);
  player.vx=Math.max(-speed,Math.min(speed,player.vx));
  player.vy=Math.min(850,player.vy+1500*dt);

  const oldY=player.y;
  const wasGrounded=player.grounded;
  player.x+=player.vx*dt;
  player.y+=player.vy*dt;
  player.x=Math.max(0,Math.min(WORLD_W-player.w,player.x));
  player.grounded=false;

  platforms.forEach(p=>{
    if(p.hidden&&state.senseTimer<=0)return;
    if(overlap(player,p) && oldY+player.h<=p.y+10 && player.vy>=0){
      player.y=p.y-player.h;
      player.vy=0;
      player.grounded=true;
    }
  });
  if(player.grounded&&!wasGrounded){
    player.landingTime=.2;
    player.jumpTime=0;
  }

  bosses.forEach(boss=>{
    if(boss.alive)updateBoss(boss,dt);
  });

  hazards.forEach(h=>{
    if(overlap(player,{x:h.x,y:h.y-12,w:h.w,h:h.h+12}))damage(10);
  });
  updateTraps();

  items.forEach(item=>{
    if(!item.got&&(!item.hidden||state.senseTimer>0)&&overlap(player,item)){
      item.got=true;
      if(item.kind==="manuscript"){
        state.manuscripts++;
        document.getElementById("objective").textContent="手稿已取回：继续向前";
        showDialogue(character==="aether"
          ? [["残页","仪式并未终结。祭司曾将完整的执念拆为两份。"],["艾瑟","两份……字迹里还剩下第三种笔迹。"]]
          : [["残响","有人在别处等你，可声音却从记忆深处传来。"],["伊琳","等待我的，会不会是我自己？"]]);
      }else{
        state.mind=Math.min(100,state.mind+8);
      }
      updateMeters();
    }
  });

  if(overlap(player,anchor)){
    started=false;
    endingPending=true;
    showDialogue([["稳定锚点","灰壳回廊的尽头仍在缓慢消融。"],["余音","世间千万次错过，终换一次遥遥相逢。"]]);
  }
  if(player.y>VIEW_H+120){damage(100);}

  const zone=zoneBounds.findIndex((edge,index)=>index<zoneBounds.length-1&&player.x>=edge&&player.x<zoneBounds[index+1]);
  if(zone>=0){
    const shown=document.getElementById("areaLabel");
    if(shown.textContent!==zoneNames[zone])shown.textContent=zoneNames[zone];
  }
  const objective=document.getElementById("objective");
  if(objective.textContent==="抵达前方的稳定锚点"&&player.x>WORLD_W*.28)objective.textContent="沿着残响，继续深入墟境";

  const target=Math.max(0,Math.min(WORLD_W-VIEW_W,player.x-VIEW_W*.38));
  cameraX+=(target-cameraX)*Math.min(1,dt*5);
  updateBossHud();
}

function updateBoss(target,dt){
  target.x+=target.vx*dt;
  if(target.x<target.minX||target.x+target.w>target.maxX){
    target.vx*=-1;
    target.x=Math.max(target.minX,Math.min(target.maxX-target.w,target.x));
  }
  if(!overlap(player,target))return;
  if(player.vy>220&&player.y+player.h-target.y<34){
    target.hp--;
    player.vy=-510;
    state.mind=Math.min(100,state.mind+5);
    updateMeters();
    if(target.hp===0){
      target.alive=false;
      const line=character==="aether"
        ?["艾瑟","这段残响终于停止重复。原来被封存的是一段告别。"]
        :["伊琳","我听见了。那不是呼唤，是终于能够放下的声音。"];
      showDialogue([[target.name,"你终于抵达了这段记忆的尽头。"],line]);
    }
  }else damage(18);
}

function draw(){
  drawBackground();
  ctx.save();
  ctx.translate(-cameraX,0);
  drawPlatforms();
  drawZoneDetails();
  drawTraps();
  drawEchoes();
  items.forEach(drawItem);
  bosses.forEach(boss=>{if(boss.alive)drawBoss(boss);});
  drawAnchor();
  drawPlayer();
  ctx.restore();
  drawForeground();
}

function drawBackground(){
  const zone=Math.max(0,zoneBounds.findIndex((edge,index)=>index<zoneBounds.length-1&&player.x>=edge&&player.x<zoneBounds[index+1]));
  const sky=ctx.createLinearGradient(0,0,0,VIEW_H);
  sky.addColorStop(0,"#202a36");
  sky.addColorStop(.58,"#303743");
  sky.addColorStop(1,"#11171d");
  ctx.fillStyle=sky;
  ctx.fillRect(0,0,VIEW_W,VIEW_H);

  let from=zone,to=zone,blend=1;
  if(zone>0&&player.x-zoneBounds[zone]<110){
    from=zone-1;
    blend=(player.x-(zoneBounds[zone]-110))/220;
  }else if(zone<zoneNames.length-1&&zoneBounds[zone+1]-player.x<110){
    to=zone+1;
    blend=(player.x-(zoneBounds[zone+1]-110))/220;
  }
  blend=Math.max(0,Math.min(1,blend));
  drawSceneLayer(from,from===to?1:1-blend);
  if(to!==from)drawSceneLayer(to,blend);

  const tint=["rgba(15,21,30,.08)","rgba(50,56,66,.08)","rgba(16,24,39,.08)","rgba(37,27,56,.1)","rgba(20,29,39,.08)"][zone];
  ctx.fillStyle=tint;
  ctx.fillRect(0,0,VIEW_W,VIEW_H);
  const mist=ctx.createLinearGradient(0,VIEW_H*.61,0,VIEW_H);
  mist.addColorStop(0,"rgba(207,215,220,0)");
  mist.addColorStop(1,zone===3?"rgba(147,131,177,.17)":"rgba(190,205,209,.16)");
  ctx.fillStyle=mist;
  ctx.fillRect(0,VIEW_H*.61,VIEW_W,VIEW_H*.39);

  ctx.fillStyle="rgba(238,240,242,.23)";
  for(let i=0;i<30;i++){
    const x=(i*97-cameraX*.18+Math.sin(elapsed+i)*12+VIEW_W*2)%VIEW_W;
    const y=95+(i*83)%480;
    ctx.globalAlpha=.35+Math.sin(elapsed+i*1.7)*.2;
    ctx.fillRect(x,y,1+(i%3),1+(i%3));
  }
  ctx.globalAlpha=1;
}

function drawSceneLayer(index,alpha){
  const image=sceneImages[index];
  if(!image.complete||!image.naturalWidth)return;
  const progress=Math.max(0,Math.min(1,(player.x-zoneBounds[index])/(zoneBounds[index+1]-zoneBounds[index])));
  const pan=progress*280;
  ctx.save();
  ctx.globalAlpha=alpha;
  ctx.drawImage(image,0,0,image.naturalWidth,image.naturalHeight,-pan,0,VIEW_W+280,VIEW_H);
  ctx.restore();
}

function drawZoneSilhouettes(zone){
  ctx.save();
  ctx.translate(-cameraX*.28,0);
  if(zone===0){
    const x=zoneBounds[0];
    ctx.fillStyle="rgba(95,112,121,.16)";
    ctx.fillRect(280,270,180,340);ctx.fillRect(760,220,250,390);ctx.fillRect(1210,300,170,310);ctx.fillRect(1740,210,290,400);
    ctx.strokeStyle="rgba(169,185,193,.12)";ctx.lineWidth=4;
    for(let x=0;x<900;x+=230){ctx.beginPath();ctx.moveTo(x,610);ctx.quadraticCurveTo(x+65,300,x+180,610);ctx.stroke();}
    ctx.fillStyle="rgba(17,25,30,.78)";
    ctx.beginPath();ctx.moveTo(x+55,610);ctx.lineTo(x+75,365);ctx.lineTo(x+125,302);ctx.lineTo(x+168,352);ctx.lineTo(x+184,610);ctx.closePath();ctx.fill();
    ctx.beginPath();ctx.moveTo(x+490,610);ctx.lineTo(x+520,420);ctx.lineTo(x+552,374);ctx.lineTo(x+580,420);ctx.lineTo(x+602,610);ctx.closePath();ctx.fill();
    ctx.strokeStyle="rgba(173,190,198,.22)";ctx.lineWidth=2;
    ctx.beginPath();ctx.moveTo(x+52,362);ctx.lineTo(x+92,342);ctx.lineTo(x+112,362);ctx.moveTo(x+518,418);ctx.lineTo(x+548,403);ctx.lineTo(x+578,420);ctx.stroke();
    drawCarvedPillar(x+185,610,72,270,"#9aa9ae");
    // Broken blocks and chips at the floor edge.
    ctx.fillStyle="rgba(123,140,147,.28)";
    for(let n=0;n<9;n++){
      const rx=x+20+n*83;
      ctx.beginPath();ctx.moveTo(rx,610);ctx.lineTo(rx+10,594-(n%3)*7);ctx.lineTo(rx+37,598);ctx.lineTo(rx+48,610);ctx.closePath();ctx.fill();
    }
  }else if(zone===1){
    ctx.fillStyle="rgba(105,103,119,.18)";
    for(let x=850;x<1950;x+=210){ctx.beginPath();ctx.moveTo(x,610);ctx.lineTo(x+65,180+(x%4)*22);ctx.lineTo(x+105,610);ctx.fill();}
    ctx.fillStyle="rgba(126,149,150,.12)";
    for(let x=940;x<1900;x+=280){ctx.beginPath();ctx.ellipse(x,586,90,16,0,0,Math.PI*2);ctx.fill();}
  }else if(zone===2){
    ctx.fillStyle="rgba(120,126,143,.16)";
    for(let x=1900;x<2900;x+=130){ctx.fillRect(x,220,18,390);ctx.fillRect(x+48,280,84,8);}
    ctx.strokeStyle="rgba(177,185,202,.13)";ctx.lineWidth=2;
    for(let x=1930;x<2900;x+=260){ctx.strokeRect(x,255,190,228);}
  }else if(zone===3){
    ctx.strokeStyle="rgba(169,158,195,.19)";ctx.lineWidth=2;
    for(let x=2900;x<3900;x+=180){
      ctx.beginPath();ctx.moveTo(x,140);ctx.lineTo(x+80,230);ctx.lineTo(x+25,350);ctx.lineTo(x+142,445);ctx.stroke();
    }
    ctx.fillStyle="rgba(119,111,153,.16)";
    for(let x=3000;x<3900;x+=260){ctx.beginPath();ctx.moveTo(x,610);ctx.lineTo(x+50,360);ctx.lineTo(x+92,610);ctx.fill();}
  }else{
    ctx.fillStyle="rgba(134,148,160,.17)";
    for(let x=3900;x<5000;x+=260){
      ctx.fillRect(x,145,28,465);
      ctx.fillRect(x-30,145,88,18);
      ctx.beginPath();ctx.moveTo(x-72,145);ctx.lineTo(x+14,60);ctx.lineTo(x+100,145);ctx.fill();
    }
    ctx.strokeStyle="rgba(191,201,205,.14)";ctx.lineWidth=2;
    ctx.beginPath();ctx.arc(4450,270,180,Math.PI,Math.PI*2);ctx.stroke();
    ctx.beginPath();ctx.arc(4450,270,140,Math.PI,Math.PI*2);ctx.stroke();
  }
  ctx.restore();
}

function drawArchitecture(){
  ctx.fillStyle="#11191e";
  ctx.fillRect(-100,80,360,530);
  ctx.fillRect(260,120,70,490);
  ctx.fillRect(520,170,90,440);
  ctx.fillRect(990,100,130,510);
  ctx.fillRect(1450,140,90,470);
  ctx.fillRect(1880,90,160,520);
  ctx.fillRect(2240,150,220,460);

  ctx.strokeStyle="rgba(148,168,177,.13)";
  ctx.lineWidth=3;
  ctx.beginPath();
  ctx.moveTo(0,610);
  ctx.bezierCurveTo(260,520,420,610,680,510);
  ctx.bezierCurveTo(960,400,1100,590,1360,520);
  ctx.bezierCurveTo(1700,430,2020,560,2600,480);
  ctx.stroke();

  ctx.strokeStyle="rgba(173,188,195,.08)";
  ctx.lineWidth=1;
  for(let x=70;x<2500;x+=130){
    ctx.beginPath();ctx.moveTo(x,610);ctx.lineTo(x+(x%3)*30,180);ctx.stroke();
  }
}

function drawPlatforms(){
  platforms.forEach(p=>{
    if(p.hidden&&state.senseTimer<=0)return;
    if(p.moving){
      const tone=p.material==="moss"?"rgba(158,174,157,.72)":p.material==="rift"?"rgba(178,165,207,.82)":"rgba(179,188,192,.76)";
      ctx.fillStyle=tone;
      ctx.shadowBlur=state.senseTimer>0?14:7;
      ctx.shadowColor=p.material==="rift"?"#aca0c6":"#a8bdc2";
      ctx.beginPath();ctx.roundRect(p.x,p.y,p.w,p.h,5);ctx.fill();
      ctx.shadowBlur=0;
      ctx.fillStyle="rgba(13,20,24,.75)";
      ctx.fillRect(p.x+8,p.y+5,p.w-16,3);
      return;
    }
    if(p.hidden){
      ctx.globalAlpha=.42+Math.sin(elapsed*5)*.18;
      ctx.fillStyle="#aaa1c4";
      ctx.fillRect(p.x,p.y,p.w,p.h);
      ctx.globalAlpha=1;
      return;
    }
    const stone=ctx.createLinearGradient(0,p.y,0,p.y+p.h);
    stone.addColorStop(0,"#78868b");
    stone.addColorStop(.24,"#49565d");
    stone.addColorStop(1,"#273138");
    ctx.fillStyle=stone;
    ctx.beginPath();
    ctx.moveTo(p.x,p.y+2);ctx.lineTo(p.x+p.w,p.y+2);
    ctx.lineTo(p.x+p.w-5,p.y+p.h);ctx.lineTo(p.x+7,p.y+p.h);
    ctx.closePath();ctx.fill();
    ctx.fillStyle="rgba(211,219,218,.75)";
    ctx.fillRect(p.x+2,p.y+1,p.w-4,3);
    ctx.strokeStyle="rgba(17,24,29,.55)";
    ctx.lineWidth=1;
    for(let x=p.x+34;x<p.x+p.w-8;x+=74){
      ctx.beginPath();ctx.moveTo(x,p.y+7);ctx.lineTo(x-3,p.y+Math.min(p.h-3,15));ctx.stroke();
    }
    ctx.fillStyle="rgba(206,216,215,.3)";
    for(let x=p.x+18;x<p.x+p.w-12;x+=58)ctx.fillRect(x,p.y+7,2,2);
  });
  // Moss-like dissolving edge near the start.
  ctx.fillStyle="rgba(131,151,157,.12)";
  for(let x=40;x<600;x+=25)ctx.fillRect(x,606+(x%3)*2,14,3);
  hazards.forEach(h=>drawHazard(h));
  drawLandmarks();
}

function drawZoneDetails(){
  // Local dressing provides distinct silhouettes and landmarks as the camera travels.
  ctx.save();
  ctx.lineWidth=2;
  for(let x=0;x<WORLD_W;x+=1000){
    const zone=Math.floor(x/1000);
    if(zone===0){
      ctx.strokeStyle="rgba(169,185,193,.2)";
      for(let n=0;n<3;n++){
        ctx.beginPath();ctx.moveTo(x+190+n*42,610);ctx.lineTo(x+172+n*48,470-n*28);ctx.lineTo(x+210+n*38,390-n*20);ctx.stroke();
      }
      drawCarvedPillar(x+730,610,72,320,"#7f9099");
    }else if(zone===1){
      ctx.fillStyle="rgba(99,118,121,.32)";
      ctx.beginPath();ctx.ellipse(x+105,601,150,15,0,0,Math.PI*2);ctx.fill();
      ctx.strokeStyle="rgba(169,168,174,.26)";ctx.lineWidth=5;
      ctx.beginPath();ctx.moveTo(x+360,600);ctx.bezierCurveTo(x+330,490,x+430,455,x+400,338);ctx.stroke();
      ctx.fillStyle="rgba(145,151,154,.25)";
      for(let n=0;n<6;n++){ctx.beginPath();ctx.ellipse(x+60+n*92,582,18,5,0,0,Math.PI*2);ctx.fill();}
    }else if(zone===2){
      for(let shelf=0;shelf<2;shelf++){
        const sx=x+100+shelf*460;
        ctx.fillStyle="rgba(20,25,31,.42)";
        ctx.fillRect(sx,300,210,310);
        ctx.strokeStyle="rgba(155,169,179,.38)";
        ctx.strokeRect(sx,300,210,310);
        for(let row=0;row<4;row++){
          const sy=325+row*66;
          ctx.fillStyle="rgba(149,159,168,.32)";
          ctx.fillRect(sx+12,sy+40,186,5);
          for(let book=0;book<8;book++){
            const bh=24+(book*17+row*11)%24;
            ctx.fillStyle=["#667b83","#82798c","#8a8982","#5c6e7c"][(book+row)%4];
            ctx.fillRect(sx+18+book*22,sy+40-bh,14,bh);
          }
        }
      }
      ctx.fillStyle="rgba(180,172,151,.14)";
      ctx.fillRect(x+350,555,125,5);
      ctx.fillRect(x+370,520,5,35);
      ctx.fillRect(x+445,520,5,35);
    }else if(zone===3){
      ctx.strokeStyle="rgba(177,164,203,.32)";
      for(let shard=0;shard<7;shard++){
        const sx=x+90+shard*125;
        ctx.beginPath();ctx.moveTo(sx,610);ctx.lineTo(sx+22,510-shard%3*35);ctx.lineTo(sx+55,610);ctx.stroke();
      }
      ctx.strokeStyle="rgba(179,170,200,.25)";
      ctx.beginPath();ctx.moveTo(x+300,160);ctx.lineTo(x+510,300);ctx.lineTo(x+410,390);ctx.lineTo(x+610,530);ctx.stroke();
      ctx.beginPath();ctx.moveTo(x+620,130);ctx.lineTo(x+550,240);ctx.lineTo(x+740,350);ctx.stroke();
    }else{
      drawCarvedPillar(x+130,610,76,360,"#9ba9ad");
      drawCarvedPillar(x+510,610,64,300,"#89989f");
      ctx.strokeStyle="rgba(193,201,204,.27)";
      ctx.lineWidth=3;
      ctx.beginPath();ctx.arc(x+360,310,180,Math.PI,Math.PI*2);ctx.stroke();
      ctx.beginPath();ctx.arc(x+360,310,145,Math.PI,Math.PI*2);ctx.stroke();
      ctx.beginPath();ctx.moveTo(x+180,310);ctx.lineTo(x+540,310);ctx.stroke();
    }
  }
  ctx.restore();
}

function drawCarvedPillar(x,bottom,width,height,color){
  ctx.save();
  ctx.fillStyle=color;
  ctx.globalAlpha=.22;
  ctx.beginPath();
  ctx.moveTo(x,bottom);ctx.lineTo(x+8,bottom-height+24);ctx.lineTo(x+width/2,bottom-height);
  ctx.lineTo(x+width-8,bottom-height+24);ctx.lineTo(x+width,bottom);ctx.closePath();ctx.fill();
  ctx.globalAlpha=.3;
  ctx.strokeStyle=color;ctx.lineWidth=3;
  ctx.beginPath();ctx.moveTo(x+width/2,bottom-height+18);ctx.lineTo(x+width/2,bottom-10);ctx.stroke();
  ctx.beginPath();ctx.moveTo(x-12,bottom-height+26);ctx.lineTo(x+width+12,bottom-height+26);ctx.stroke();
  ctx.restore();
}

function drawHazard(h){
  ctx.save();
  const colors={thorn:"#78828a",root:"#78737f",crystal:"#9d9ab1",rift:"#9793b7"};
  ctx.fillStyle=colors[h.style]||"#78828a";
  for(let x=h.x;x<h.x+h.w;x+=13){
    ctx.beginPath();ctx.moveTo(x,h.y+h.h);ctx.lineTo(x+6,h.y);ctx.lineTo(x+13,h.y+h.h);ctx.closePath();ctx.fill();
  }
  ctx.restore();
}

function drawTraps(){
  traps.forEach(trap=>{
    const state=trapState(trap);
    const warning=state.phase==="warning";
    const active=state.phase==="active"||state.phase==="falling"||state.phase==="impact";
    const pulse=.5+.5*Math.sin(elapsed*8);
    ctx.save();
    if(trap.kind==="tentacle"){
      const base=trap.floor;
      ctx.fillStyle="rgba(13,20,25,.8)";
      ctx.beginPath();ctx.ellipse(trap.x+trap.w/2,base-3,trap.w*.8,11,0,Math.PI,Math.PI*2);ctx.fill();
      if(warning){
        ctx.strokeStyle=`rgba(190,130,148,${.35+pulse*.45})`;
        ctx.lineWidth=3;ctx.beginPath();ctx.ellipse(trap.x+trap.w/2,base-4,trap.w*.75,12,0,0,Math.PI*2);ctx.stroke();
      }
      if(active){
        const reach=145*Math.sin(Math.min(1,state.progress*4)*Math.PI/2);
        ctx.strokeStyle="#667d7f";ctx.lineWidth=15;ctx.lineCap="round";
        ctx.beginPath();ctx.moveTo(trap.x+trap.w/2,base);
        ctx.bezierCurveTo(trap.x+trap.w*.1,base-reach*.45,trap.x+trap.w*.9,base-reach*.75,trap.x+trap.w*.62,base-reach);ctx.stroke();
        ctx.strokeStyle="rgba(195,204,194,.72)";ctx.lineWidth=2;
        ctx.beginPath();ctx.moveTo(trap.x+trap.w/2,base);
        ctx.bezierCurveTo(trap.x+trap.w*.1,base-reach*.45,trap.x+trap.w*.9,base-reach*.75,trap.x+trap.w*.62,base-reach);ctx.stroke();
      }
    }else if(trap.kind==="spores"){
      const cx=trap.x+trap.w/2,cy=trap.y+trap.h/2;
      ctx.fillStyle=warning?"rgba(194,174,128,.09)":"rgba(147,171,143,.16)";
      ctx.beginPath();ctx.ellipse(cx,cy,trap.w*.55,trap.h*.5,0,0,Math.PI*2);ctx.fill();
      ctx.strokeStyle=warning?`rgba(216,191,133,${.3+pulse*.5})`:"rgba(171,201,156,.7)";
      ctx.lineWidth=2;ctx.beginPath();ctx.ellipse(cx,cy,trap.w*.55,trap.h*.5,0,0,Math.PI*2);ctx.stroke();
      for(let i=0;i<11;i++){
        const angle=elapsed*.35+i*Math.PI*2/11;
        const radius=18+(i*19)%48;
        const x=cx+Math.cos(angle)*radius;
        const y=cy+Math.sin(angle)*radius*.72+Math.sin(elapsed*2+i)*6;
        ctx.fillStyle=active?"rgba(200,218,156,.8)":"rgba(187,197,158,.45)";
        ctx.beginPath();ctx.arc(x,y,2+(i%3),0,Math.PI*2);ctx.fill();
      }
    }else if(trap.kind==="eye-beam"){
      const eyeX=trap.x+15,eyeY=trap.y-12;
      ctx.fillStyle="rgba(18,23,31,.85)";
      ctx.beginPath();ctx.ellipse(eyeX,eyeY,24,16,0,0,Math.PI*2);ctx.fill();
      ctx.strokeStyle=warning?`rgba(218,173,186,${.4+pulse*.5})`:"rgba(198,180,215,.8)";
      ctx.lineWidth=2;ctx.beginPath();ctx.ellipse(eyeX,eyeY,24,16,0,0,Math.PI*2);ctx.stroke();
      ctx.fillStyle=warning?"#bf8497":"#d4c3e2";
      ctx.beginPath();ctx.ellipse(eyeX,eyeY,7,10,0,0,Math.PI*2);ctx.fill();
      ctx.fillStyle="#171b22";ctx.beginPath();ctx.arc(eyeX,eyeY,3,0,Math.PI*2);ctx.fill();
      if(warning){
        ctx.fillStyle=`rgba(196,128,157,${.08+pulse*.1})`;
        ctx.fillRect(trap.x+12,trap.y,6,trap.h);
        ctx.strokeStyle=`rgba(211,153,176,${.25+pulse*.45})`;
        ctx.setLineDash([8,10]);ctx.beginPath();ctx.moveTo(eyeX,eyeY+15);ctx.lineTo(eyeX,trap.y+trap.h);ctx.stroke();ctx.setLineDash([]);
      }else if(active){
        const beam=ctx.createLinearGradient(trap.x,0,trap.x+30,0);
        beam.addColorStop(0,"rgba(215,168,206,.08)");beam.addColorStop(.5,"rgba(231,207,238,.85)");beam.addColorStop(1,"rgba(215,168,206,.08)");
        ctx.fillStyle=beam;ctx.fillRect(trap.x+8,trap.y,14,trap.h);
      }
    }else if(trap.kind==="falling-rock"){
      if(warning){
        ctx.strokeStyle=`rgba(205,165,146,${.35+pulse*.45})`;ctx.lineWidth=2;
        ctx.setLineDash([7,7]);ctx.beginPath();ctx.moveTo(trap.x+trap.w/2,trap.startY);ctx.lineTo(trap.x+trap.w/2,trap.landingY+trap.h);ctx.stroke();ctx.setLineDash([]);
        ctx.fillStyle=`rgba(211,167,146,${.3+pulse*.35})`;ctx.fillRect(trap.x-22,trap.landingY+trap.h,trap.w+44,4);
      }
      if(state.phase==="falling"||state.phase==="impact"){
        const y=state.phase==="falling"?trap.startY+(trap.landingY-trap.startY)*state.progress:trap.landingY;
        ctx.fillStyle="#555a60";ctx.strokeStyle="#a5a09a";ctx.lineWidth=2;
        ctx.beginPath();ctx.moveTo(trap.x+12,y);ctx.lineTo(trap.x+trap.w*.68,y-7);ctx.lineTo(trap.x+trap.w,y+18);ctx.lineTo(trap.x+trap.w-6,y+trap.h-8);ctx.lineTo(trap.x+19,y+trap.h);ctx.lineTo(trap.x,y+trap.h*.55);ctx.closePath();ctx.fill();ctx.stroke();
        if(state.phase==="impact"){
          ctx.strokeStyle=`rgba(208,183,164,${1-state.progress*.75})`;
          ctx.beginPath();ctx.ellipse(trap.x+trap.w/2,trap.landingY+trap.h,26+state.progress*72,8+state.progress*16,0,0,Math.PI*2);ctx.stroke();
        }
      }
    }else if(trap.kind==="singularity"){
      const radius=trap.radius;
      ctx.fillStyle=warning?"rgba(173,146,203,.035)":"rgba(119,103,158,.1)";
      ctx.beginPath();ctx.arc(trap.x,trap.y,radius,0,Math.PI*2);ctx.fill();
      ctx.strokeStyle=warning?`rgba(185,162,210,${.2+pulse*.35})`:"rgba(182,161,219,.58)";
      ctx.lineWidth=2;
      for(let ring=0;ring<3;ring++){
        ctx.beginPath();ctx.ellipse(trap.x,trap.y,radius*(.42+ring*.18),radius*(.18+ring*.12),elapsed*.12+ring*.8,0,Math.PI*2);ctx.stroke();
      }
      const core=ctx.createRadialGradient(trap.x,trap.y,2,trap.x,trap.y,trap.core);
      core.addColorStop(0,"rgba(8,10,19,.98)");core.addColorStop(.7,"rgba(43,37,66,.85)");core.addColorStop(1,"rgba(165,142,201,.15)");
      ctx.fillStyle=core;ctx.beginPath();ctx.arc(trap.x,trap.y,trap.core,0,Math.PI*2);ctx.fill();
    }else if(trap.kind==="ritual-sigil"){
      const y=trap.floor-3;
      ctx.strokeStyle=warning?`rgba(196,156,204,${.3+pulse*.45})`:"rgba(205,171,220,.82)";
      ctx.lineWidth=2;ctx.beginPath();ctx.ellipse(trap.x,y,trap.radius,19,0,0,Math.PI*2);ctx.stroke();
      ctx.beginPath();ctx.ellipse(trap.x,y,trap.radius*.64,12,elapsed*.15,0,Math.PI*2);ctx.stroke();
      ctx.beginPath();ctx.moveTo(trap.x-trap.radius*.62,y);ctx.lineTo(trap.x+trap.radius*.62,y);
      ctx.moveTo(trap.x,y-16);ctx.lineTo(trap.x,y+16);
      ctx.moveTo(trap.x-trap.radius*.42,y-10);ctx.lineTo(trap.x+trap.radius*.42,y+10);ctx.stroke();
      if(active){
        ctx.fillStyle="rgba(173,132,195,.14)";
        ctx.fillRect(trap.x-trap.radius,y-150,trap.radius*2,150);
      }
    }
    ctx.restore();
  });
}

function drawLandmarks(){
  // Distinct silhouettes make each region readable while keeping the camera orthographic.
  ctx.save();
  ctx.globalAlpha=.72;
  for(let x=0;x<WORLD_W;x+=500){
    const zone=Math.min(4,Math.floor(x/1000));
    if(zone===1){
      ctx.strokeStyle="rgba(149,143,161,.32)";ctx.lineWidth=8;
      ctx.beginPath();ctx.moveTo(x+100,600);ctx.bezierCurveTo(x+72,490,x+154,430,x+120,325);ctx.stroke();
      ctx.fillStyle="rgba(140,145,150,.25)";ctx.beginPath();ctx.ellipse(x+194,590,68,12,0,0,Math.PI*2);ctx.fill();
    }else if(zone===2){
      ctx.fillStyle="rgba(208,206,222,.3)";
      for(let page=0;page<4;page++){
        const px=x+116+page*72;
        const py=250+(page%2)*104;
        ctx.fillRect(px,py,2,18);
        ctx.fillRect(px+8,py+5,2,12);
      }
    }else if(zone===3){
      ctx.strokeStyle="rgba(180,170,204,.26)";ctx.lineWidth=4;
      ctx.beginPath();ctx.moveTo(x+90,560);ctx.lineTo(x+155,420);ctx.lineTo(x+122,310);ctx.lineTo(x+208,210);ctx.stroke();
    }else if(zone===4){
      ctx.fillStyle="rgba(160,172,181,.25)";
      ctx.fillRect(x+90,360,22,250);ctx.fillRect(x+250,320,24,290);
      ctx.beginPath();ctx.moveTo(x+62,360);ctx.lineTo(x+101,300);ctx.lineTo(x+140,360);ctx.fill();
      ctx.beginPath();ctx.moveTo(x+218,320);ctx.lineTo(x+262,255);ctx.lineTo(x+306,320);ctx.fill();
    }
  }
  ctx.restore();
}

function drawEchoes(){
  echoes.forEach((e,index)=>{
    ctx.save();
    const alpha=.9+Math.sin(elapsed*1.2+index)*.06;
    const image=actorImages[e.image];
    ctx.globalAlpha=alpha;
    ctx.shadowBlur=24;
    ctx.shadowColor=index%2?"#aaa1c4":"#aab8bd";
    if(image.complete&&image.naturalWidth){
      const bob=Math.sin(elapsed*1.5+index)*3;
      ctx.drawImage(image,e.x-49,e.y-148+bob,98,148);
    }else{
      ctx.fillStyle="rgba(170,184,189,.3)";
      ctx.beginPath();ctx.ellipse(e.x,e.y-60,27,54,0,0,Math.PI*2);ctx.fill();
    }
    ctx.shadowBlur=0;
    if(Math.abs(player.x-e.x)<115){
      ctx.globalAlpha=.8;
      ctx.fillStyle="#c6d1d4";ctx.font="12px Microsoft YaHei";ctx.textAlign="center";
      ctx.fillText(`靠近交谈 · J 重听`,e.x,e.y-158);
    }
    ctx.restore();
  });
}

function drawItem(item){
  if(item.got||(item.hidden&&state.senseTimer<=0))return;
  ctx.save();
  ctx.translate(item.x,item.y);
  ctx.shadowBlur=item.hidden?24:16;
  ctx.shadowColor=item.kind==="manuscript"?"#b4c4ca":"#aaa1c4";
  ctx.fillStyle=item.kind==="manuscript"?"#9dafb6":"#aaa1c4";
  ctx.fillRect(-3,0,16,24);
  ctx.strokeStyle="#d2dde1";
  ctx.beginPath();ctx.moveTo(1,7);ctx.lineTo(10,7);ctx.moveTo(1,12);ctx.lineTo(10,12);ctx.stroke();
  ctx.restore();
}

function drawBoss(target){
  const image=actorImages[target.image];
  if(!image.complete||!image.naturalWidth)return;
  const bob=Math.sin(elapsed*1.7+target.homeX)*4;
  ctx.save();
  ctx.globalAlpha=.96;
  ctx.shadowBlur=25;
  ctx.shadowColor=target.image==="final-priest"?"rgba(191,157,213,.62)":"rgba(179,197,208,.48)";
  ctx.drawImage(image,target.x-34,target.y-55+bob,target.w+68,target.h+55);
  ctx.shadowBlur=0;
  ctx.fillStyle="rgba(7,12,17,.72)";
  ctx.font="12px Microsoft YaHei";
  ctx.textAlign="center";
  ctx.fillText(target.name,target.x+target.w/2,target.y-62+bob);
  ctx.restore();
}

function drawEnemy(){
  ctx.save();
  const hover=Math.sin(elapsed*1.8)*5;
  ctx.translate(enemy.x,enemy.y);
  ctx.translate(0,hover);

  const mantle=ctx.createLinearGradient(10,0,94,0);
  mantle.addColorStop(0,"rgba(47,64,72,.96)");
  mantle.addColorStop(.5,"rgba(121,139,145,.94)");
  mantle.addColorStop(1,"rgba(48,61,68,.96)");
  ctx.fillStyle="rgba(177,197,203,.13)";
  ctx.beginPath();
  ctx.ellipse(50,53,43,51,0,0,Math.PI*2);ctx.fill();
  ctx.strokeStyle="rgba(188,204,208,.42)";ctx.lineWidth=1.5;
  ctx.beginPath();ctx.ellipse(50,53,50,59,0,elapsed*.25,elapsed*.25+Math.PI*1.55);ctx.stroke();

  ctx.fillStyle=mantle;
  ctx.beginPath();
  ctx.moveTo(31,35);ctx.quadraticCurveTo(50,23,70,37);
  ctx.quadraticCurveTo(88,58,93,99);ctx.lineTo(82,106);
  ctx.lineTo(71,95);ctx.lineTo(57,108);ctx.lineTo(45,99);
  ctx.lineTo(25,109);ctx.lineTo(11,99);ctx.quadraticCurveTo(16,55,31,35);ctx.closePath();ctx.fill();
  ctx.strokeStyle="rgba(205,219,221,.34)";ctx.lineWidth=2;
  ctx.beginPath();ctx.moveTo(32,44);ctx.quadraticCurveTo(25,73,25,97);
  ctx.moveTo(65,42);ctx.quadraticCurveTo(77,70,81,98);
  ctx.moveTo(47,43);ctx.lineTo(51,99);ctx.stroke();

  ctx.fillStyle="#a5b2b4";
  ctx.beginPath();ctx.ellipse(50,25,17,20,0,0,Math.PI*2);ctx.fill();
  ctx.fillStyle="#34434a";
  ctx.beginPath();ctx.arc(50,22,18,Math.PI,Math.PI*2);ctx.quadraticCurveTo(69,32,64,39);ctx.lineTo(57,34);ctx.lineTo(51,40);ctx.lineTo(44,34);ctx.lineTo(36,39);ctx.quadraticCurveTo(31,28,32,21);ctx.closePath();ctx.fill();
  ctx.fillStyle="#20282d";
  ctx.beginPath();ctx.ellipse(55,26,2,3,0,0,Math.PI*2);ctx.fill();
  ctx.fillStyle="rgba(226,230,224,.8)";
  ctx.beginPath();ctx.ellipse(55,26,4,2,0,0,Math.PI*2);ctx.fill();
  ctx.fillStyle="#d6e0df";ctx.globalAlpha=.72;
  ctx.beginPath();ctx.arc(56,26,1.3,0,Math.PI*2);ctx.fill();

  // Suspended quill-like fragments orbit the unfinished scholar.
  ctx.globalAlpha=.55;
  for(let i=0;i<3;i++){
    const angle=elapsed*.7+i*Math.PI*2/3;
    const px=50+Math.cos(angle)*49;
    const py=56+Math.sin(angle)*31;
    ctx.save();ctx.translate(px,py);ctx.rotate(angle);
    ctx.fillStyle="#b6c8cc";
    ctx.beginPath();ctx.moveTo(0,-8);ctx.quadraticCurveTo(7,-2,0,9);ctx.quadraticCurveTo(-6,0,0,-8);ctx.fill();
    ctx.restore();
  }
  ctx.restore();
}

function drawEnemyVariant(target,style){
  ctx.save();
  const hover=Math.sin(elapsed*1.6+(style==="bog"?1:2))*5;
  ctx.translate(target.x,target.y+hover);
  if(style==="bog"){
    const skin=ctx.createLinearGradient(8,0,92,0);
    skin.addColorStop(0,"#3d4849");skin.addColorStop(.5,"#7f8a82");skin.addColorStop(1,"#353f43");
    ctx.fillStyle="rgba(176,189,178,.12)";
    ctx.beginPath();ctx.ellipse(52,56,47,51,0,0,Math.PI*2);ctx.fill();
    ctx.fillStyle=skin;
    ctx.beginPath();
    ctx.moveTo(31,31);ctx.quadraticCurveTo(51,20,70,33);ctx.lineTo(82,75);
    ctx.quadraticCurveTo(77,99,66,106);ctx.lineTo(58,91);ctx.lineTo(47,108);
    ctx.lineTo(35,91);ctx.lineTo(22,103);ctx.quadraticCurveTo(18,65,31,31);ctx.fill();
    ctx.strokeStyle="rgba(191,203,191,.5)";ctx.lineWidth=2;
    ctx.beginPath();ctx.moveTo(28,39);ctx.quadraticCurveTo(11,59,8,88);
    ctx.moveTo(70,37);ctx.quadraticCurveTo(94,61,94,88);ctx.stroke();
    // Crown of reed-like tendrils and a porcelain faceplate.
    ctx.strokeStyle="rgba(165,178,160,.8)";ctx.lineWidth=3;
    for(let i=0;i<5;i++){
      const ox=34+i*9;
      ctx.beginPath();ctx.moveTo(ox,28);ctx.bezierCurveTo(ox-14,11-i%2*8,ox+13,9,ox+2,1+i%3*7);ctx.stroke();
    }
    ctx.fillStyle="#c1b9ad";
    ctx.beginPath();ctx.ellipse(52,39,14,18,0,0,Math.PI*2);ctx.fill();
    ctx.fillStyle="#40464a";
    ctx.beginPath();ctx.moveTo(42,35);ctx.quadraticCurveTo(51,28,63,36);ctx.lineTo(61,44);ctx.quadraticCurveTo(52,40,43,45);ctx.fill();
    ctx.fillStyle="#d7ccbb";
    ctx.beginPath();ctx.arc(54,39,2,0,Math.PI*2);ctx.fill();
    ctx.strokeStyle="rgba(182,202,182,.42)";
    for(let i=0;i<3;i++){
      ctx.beginPath();ctx.moveTo(36+i*11,78);ctx.lineTo(31+i*13,91+i%2*8);ctx.stroke();
    }
    // Water beads orbit the drowned sentinel.
    for(let i=0;i<4;i++){
      const a=elapsed*.8+i*Math.PI/2;
      ctx.fillStyle="rgba(188,210,205,.7)";
      ctx.beginPath();ctx.ellipse(52+Math.cos(a)*49,54+Math.sin(a)*31,3,6,a,0,Math.PI*2);ctx.fill();
    }
  }else{
    const phase=elapsed*1.1;
    ctx.strokeStyle="rgba(183,167,218,.35)";ctx.lineWidth=2;
    ctx.beginPath();ctx.ellipse(66,72,65,49,phase*.15,0,Math.PI*2);ctx.stroke();
    ctx.beginPath();ctx.ellipse(66,72,47,67,-phase*.12,0,Math.PI*2);ctx.stroke();
    const robe=ctx.createLinearGradient(18,0,112,0);
    robe.addColorStop(0,"#403f52");robe.addColorStop(.5,"#9290a6");robe.addColorStop(1,"#454357");
    ctx.fillStyle="rgba(170,159,204,.14)";
    ctx.beginPath();ctx.ellipse(66,75,56,61,0,0,Math.PI*2);ctx.fill();
    ctx.fillStyle=robe;
    ctx.beginPath();
    ctx.moveTo(48,42);ctx.quadraticCurveTo(65,31,82,44);ctx.lineTo(104,113);
    ctx.lineTo(91,124);ctx.lineTo(78,112);ctx.lineTo(66,133);ctx.lineTo(53,114);
    ctx.lineTo(36,127);ctx.lineTo(26,113);ctx.closePath();ctx.fill();
    ctx.strokeStyle="rgba(218,210,235,.45)";ctx.lineWidth=2;
    ctx.beginPath();ctx.moveTo(47,51);ctx.lineTo(46,111);ctx.moveTo(80,51);ctx.lineTo(89,111);ctx.stroke();
    ctx.fillStyle="#aaa9b6";
    ctx.beginPath();ctx.ellipse(66,31,17,20,0,0,Math.PI*2);ctx.fill();
    ctx.fillStyle="#333540";
    ctx.beginPath();ctx.moveTo(50,29);ctx.quadraticCurveTo(57,10,78,19);ctx.lineTo(82,29);ctx.lineTo(75,26);ctx.lineTo(69,34);ctx.lineTo(62,27);ctx.lineTo(53,35);ctx.closePath();ctx.fill();
    ctx.fillStyle="#d6d5dc";
    ctx.beginPath();ctx.ellipse(70,32,5,2,0,0,Math.PI*2);ctx.fill();
    ctx.fillStyle="#e1d8f4";ctx.shadowBlur=15;ctx.shadowColor="#b9a9dc";
    ctx.beginPath();ctx.arc(70,32,2.4,0,Math.PI*2);ctx.fill();ctx.shadowBlur=0;
    // Five floating shards rotate around the broken priest's halo.
    for(let i=0;i<5;i++){
      const a=phase+i*Math.PI*2/5;
      const px=66+Math.cos(a)*68,py=72+Math.sin(a)*52;
      ctx.save();ctx.translate(px,py);ctx.rotate(a+.4);
      ctx.fillStyle="rgba(190,180,224,.78)";
      ctx.beginPath();ctx.moveTo(0,-11);ctx.lineTo(6,0);ctx.lineTo(0,12);ctx.lineTo(-5,1);ctx.closePath();ctx.fill();
      ctx.restore();
    }
  }
  ctx.restore();
}

function drawAnchor(){
  ctx.save();
  ctx.translate(anchor.x,anchor.y);
  ctx.fillStyle="rgba(111,132,141,.18)";
  ctx.fillRect(-10,-12,66,128);
  ctx.strokeStyle="rgba(174,193,202,.72)";
  ctx.lineWidth=2;
  ctx.strokeRect(-4,-4,54,116);
  ctx.fillStyle="#d2dde1";
  ctx.globalAlpha=.7+Math.sin(elapsed*2)*.15;
  ctx.beginPath();ctx.moveTo(23,18);ctx.lineTo(38,72);ctx.lineTo(23,102);ctx.lineTo(8,72);ctx.closePath();ctx.fill();
  ctx.restore();
}

function drawPlayer(){
  const stride=Math.abs(player.vx)>22?Math.sin(elapsed*12)*2.5:Math.sin(elapsed*2)*.5;
  const image=actorImages[character];
  const feet=player.y+player.h;
  const floor=platforms.reduce((nearest,p)=>{
    if(p.hidden&&state.senseTimer<=0)return nearest;
    if(player.x+player.w>p.x&&player.x<p.x+p.w&&p.y>=feet-3&&p.y<nearest)return p.y;
    return nearest;
  },VIEW_H);
  const jumpHeight=Math.max(0,floor-feet);
  const shadowScale=Math.max(.35,1-jumpHeight/280);
  ctx.fillStyle=`rgba(5,9,13,${Math.max(.08,.38-jumpHeight/700)})`;
  ctx.beginPath();ctx.ellipse(player.x+player.w/2,floor-2,24*shadowScale,5*shadowScale,0,0,Math.PI*2);ctx.fill();
  ctx.save();
  ctx.translate(player.x+player.w/2,feet);
  ctx.globalAlpha=player.invulnerable>0?.55+Math.sin(elapsed*25)*.25:1;
  if(image.complete&&image.naturalWidth){
    const height=118;
    const width=height*image.naturalWidth/image.naturalHeight;
    const sourceFacing=character==="irene"?-1:1;
    const landing=player.landingTime>0?Math.sin(player.landingTime/.2*Math.PI):0;
    const rising=!player.grounded&&player.vy<0;
    const falling=!player.grounded&&player.vy>130;
    const scaleX=1+landing*.12+(rising?.04:0);
    const scaleY=1-landing*.13+(rising?.07:0)+(falling?-.025:0);
    ctx.translate(0,-height/2);
    ctx.rotate(player.grounded?0:(rising?-player.facing*.08:falling?player.facing*.055:0));
    if(player.facing!==sourceFacing)ctx.scale(-1,1);
    ctx.scale(scaleX,scaleY);
    ctx.shadowBlur=10;
    ctx.shadowColor=character==="aether"?"rgba(146,185,201,.24)":"rgba(179,153,196,.3)";
    ctx.drawImage(image,-width/2,-height/2,width,height);
  }else{
    ctx.translate(0,-player.h-8);
    ctx.scale(1.22,1.22);
    if(player.facing<0)ctx.scale(-1,1);
    drawCharacterArt(ctx,character,1,elapsed,stride);
  }
  ctx.restore();
}

function drawCharacterArt(c,type,scale,time,stride){
  c.save();
  c.scale(scale,scale);
  c.fillStyle="rgba(0,0,0,.34)";
  c.beginPath();c.ellipse(0,92,28,4,0,0,Math.PI*2);c.fill();

  if(type==="aether"){
    const robe=c.createLinearGradient(-22,0,24,0);
    robe.addColorStop(0,"#2b424d");robe.addColorStop(.45,"#8199a2");robe.addColorStop(1,"#3b5059");
    c.fillStyle="#3b535d";
    c.beginPath();c.moveTo(-12,30);c.quadraticCurveTo(-20,54,-17+stride,84);c.lineTo(-11,88);c.lineTo(-4,57);c.closePath();c.fill();
    c.fillStyle=robe;
    c.beginPath();c.moveTo(-12,27);c.quadraticCurveTo(-8,20,3,22);c.quadraticCurveTo(15,23,18,38);
    c.quadraticCurveTo(21,59,19+stride,83);c.quadraticCurveTo(1,91,-21,85);
    c.quadraticCurveTo(-17,57,-17,39);c.closePath();c.fill();
    c.strokeStyle="rgba(215,228,231,.48)";c.lineWidth=1.4;
    c.beginPath();c.moveTo(-13,37);c.quadraticCurveTo(-13,61,-16,81);c.moveTo(10,36);c.quadraticCurveTo(14,59,15,81);c.stroke();
    c.strokeStyle="rgba(28,48,57,.8)";c.lineWidth=2;
    c.beginPath();c.moveTo(-6,35);c.lineTo(-2,82);c.moveTo(4,34);c.lineTo(6,83);c.stroke();
    c.fillStyle="#273c45";c.fillRect(-12,71,26,4);
    c.fillStyle="#bac8ca";c.beginPath();c.arc(2,73,2,0,Math.PI*2);c.fill();
    c.fillStyle="#344e58";
    c.beginPath();c.moveTo(-8,29);c.quadraticCurveTo(4,20,13,31);c.lineTo(21,43);c.lineTo(17,50);c.lineTo(9,43);c.lineTo(-8,40);c.closePath();c.fill();
    c.fillStyle="#8299a2";
    c.beginPath();c.moveTo(12,36);c.quadraticCurveTo(19,36,21,48);c.lineTo(18,62);c.quadraticCurveTo(16,66,13,62);c.lineTo(12,50);c.lineTo(6,44);c.closePath();c.fill();
    c.fillStyle="#c9c8bf";c.beginPath();c.ellipse(16,65,3,4,0,0,Math.PI*2);c.fill();
    c.fillStyle="#1d2b31";
    c.fillRect(-11,83,9,7+stride);c.fillRect(5,83,9,7-stride);
    c.fillStyle="#627982";
    c.beginPath();c.moveTo(-13,89+stride);c.quadraticCurveTo(-7,87+stride,-1,90+stride);c.lineTo(-1,93);c.lineTo(-16,93);c.closePath();c.fill();
    c.beginPath();c.moveTo(4,89-stride);c.quadraticCurveTo(10,87-stride,15,90-stride);c.lineTo(19,93);c.lineTo(4,93);c.closePath();c.fill();
    c.fillStyle="#526a74";c.fillRect(-5,20,12,8);
    c.fillStyle="#c8c9c0";c.beginPath();c.ellipse(3,10,12,15,0,0,Math.PI*2);c.fill();
    c.fillStyle="#c8c9c0";c.beginPath();c.moveTo(11,11);c.quadraticCurveTo(17,13,14,16);c.quadraticCurveTo(14,18,10,19);c.fill();
    c.fillStyle="#aab2ad";c.beginPath();c.ellipse(-7,10,2.4,3.2,0,0,Math.PI*2);c.fill();
    c.fillStyle="#1f2e35";c.beginPath();c.arc(8,8,1.1,0,Math.PI*2);c.fill();
    c.strokeStyle="#909997";c.lineWidth=.8;c.beginPath();c.moveTo(7,17);c.quadraticCurveTo(9,19,12,17);c.stroke();
    c.fillStyle="#24343c";
    c.beginPath();c.moveTo(-9,9);c.quadraticCurveTo(-12,-7,2,-9);c.quadraticCurveTo(17,-8,19,7);
    c.quadraticCurveTo(12,3,6,6);c.quadraticCurveTo(-1,4,-9,13);c.closePath();c.fill();
    c.beginPath();c.moveTo(-7,8);c.quadraticCurveTo(-17,8,-16,19);c.quadraticCurveTo(-13,17,-8,18);c.fill();
    c.fillStyle="#273942";c.beginPath();c.ellipse(-13,4,3,5,-.4,0,Math.PI*2);c.fill();
    c.strokeStyle="#9aafb7";c.lineWidth=1;c.beginPath();c.moveTo(-12,29);c.lineTo(2,25);c.stroke();
    const tube=c.createLinearGradient(-30,0,-22,0);
    tube.addColorStop(0,"#435862");tube.addColorStop(.5,"#d1d8d8");tube.addColorStop(1,"#60737a");
    c.fillStyle=tube;c.beginPath();c.roundRect(-29,34,9,49,4);c.fill();
    c.strokeStyle="#d8e0df";c.lineWidth=1;c.beginPath();c.moveTo(-30,41);c.lineTo(-20,41);c.moveTo(-30,76);c.lineTo(-20,76);c.stroke();
  }else{
    const cloak=c.createLinearGradient(-31,0,30,0);
    cloak.addColorStop(0,"#555264");cloak.addColorStop(.47,"#a49aae");cloak.addColorStop(1,"#686275");
    c.fillStyle="#4a4658";
    c.beginPath();c.moveTo(-12,30);c.quadraticCurveTo(-24,45,-24,72);c.lineTo(-20,81+stride);c.lineTo(-12,77);c.lineTo(-8,88);c.closePath();c.fill();
    c.fillStyle=cloak;
    c.beginPath();c.moveTo(-12,28);c.quadraticCurveTo(-7,20,4,22);c.quadraticCurveTo(16,23,18,37);
    c.quadraticCurveTo(29,58,27,79+stride);c.lineTo(19,82);c.lineTo(11,89);c.lineTo(3,85);
    c.lineTo(-6,90);c.lineTo(-15,84);c.lineTo(-23,80);c.quadraticCurveTo(-22,53,-18,39);c.closePath();c.fill();
    c.strokeStyle="rgba(224,214,228,.58)";c.lineWidth=1.4;
    c.beginPath();c.moveTo(-20,75+stride);c.quadraticCurveTo(-9,69,-4,86);c.moveTo(9,33);c.quadraticCurveTo(20,54,22,76);c.stroke();
    c.fillStyle="#716a80";
    c.beginPath();c.moveTo(-11,31);c.quadraticCurveTo(0,23,12,31);c.lineTo(10,66);c.lineTo(-9,66);c.closePath();c.fill();
    c.strokeStyle="#d0c3d6";c.lineWidth=1.7;c.beginPath();c.moveTo(-12,34);c.quadraticCurveTo(0,43,14,34);c.stroke();
    c.fillStyle="#564f66";c.beginPath();c.moveTo(-12,33);c.quadraticCurveTo(-21,41,-20,57);c.lineTo(-14,64);c.lineTo(-8,49);c.closePath();c.fill();
    c.fillStyle="#cdb9aa";c.beginPath();c.ellipse(-17,64,2.7,4,0,0,Math.PI*2);c.fill();
    c.fillStyle="#332f3b";c.fillRect(-11,83,9,7+stride);c.fillRect(5,83,9,7-stride);
    c.fillStyle="#9f95ad";
    c.beginPath();c.moveTo(-14,89+stride);c.quadraticCurveTo(-8,87+stride,-1,90+stride);c.lineTo(-1,93);c.lineTo(-17,93);c.closePath();c.fill();
    c.beginPath();c.moveTo(4,89-stride);c.quadraticCurveTo(10,87-stride,15,90-stride);c.lineTo(19,93);c.lineTo(4,93);c.closePath();c.fill();
    c.fillStyle="rgba(63,57,75,.92)";
    c.beginPath();c.moveTo(-20,14);c.quadraticCurveTo(-21,-10,0,-12);c.quadraticCurveTo(23,-11,25,14);
    c.quadraticCurveTo(21,7,16,8);c.quadraticCurveTo(4,1,-7,9);c.closePath();c.fill();
    c.strokeStyle="#9e93ad";c.lineWidth=2;c.beginPath();c.moveTo(-15,14);c.quadraticCurveTo(-28,27,-24,43);c.stroke();
    c.fillStyle="#d6bda8";c.beginPath();c.ellipse(3,10,12,15,0,0,Math.PI*2);c.fill();
    c.fillStyle="#d6bda8";c.beginPath();c.moveTo(11,11);c.quadraticCurveTo(16,12,14,15);c.quadraticCurveTo(14,18,10,19);c.fill();
    c.fillStyle="#b29282";c.beginPath();c.ellipse(-7,10,2.3,3.2,0,0,Math.PI*2);c.fill();
    c.fillStyle="#594942";
    c.beginPath();c.moveTo(-8,8);c.quadraticCurveTo(-12,-8,2,-10);c.quadraticCurveTo(16,-9,18,7);
    c.quadraticCurveTo(12,3,6,6);c.quadraticCurveTo(0,3,-8,13);c.closePath();c.fill();
    c.strokeStyle="#b69d8c";c.lineWidth=1.2;c.beginPath();c.moveTo(-9,4);c.quadraticCurveTo(-14,19,-11,30);c.moveTo(-4,3);c.quadraticCurveTo(-9,20,-7,34);c.stroke();
    c.fillStyle="#51433f";c.beginPath();c.arc(8,8,1.1,0,Math.PI*2);c.fill();
    c.strokeStyle="#9b7a70";c.lineWidth=.8;c.beginPath();c.moveTo(7,17);c.quadraticCurveTo(9,19,12,17);c.stroke();
    const gem=c.createRadialGradient(-1,57,1,0,58,9);
    gem.addColorStop(0,"#e3dbea");gem.addColorStop(.4,"#b5a9c5");gem.addColorStop(1,"#756b87");
    c.fillStyle=gem;c.shadowBlur=10;c.shadowColor="#aaa1c4";c.beginPath();c.arc(1,58,5.5,0,Math.PI*2);c.fill();c.shadowBlur=0;
    c.strokeStyle="#c4b8cf";c.lineWidth=1.2;c.beginPath();c.moveTo(0,63);c.lineTo(0,71);c.stroke();
  }
  c.restore();
}

function drawForeground(){
  const grad=ctx.createLinearGradient(0,0,0,VIEW_H);
  grad.addColorStop(0,"rgba(4,7,10,.28)");
  grad.addColorStop(.18,"transparent");
  grad.addColorStop(.82,"transparent");
  grad.addColorStop(1,"rgba(4,7,10,.42)");
  ctx.fillStyle=grad;
  ctx.fillRect(0,0,VIEW_W,VIEW_H);
}

function loop(time){
  if(!started||paused)return;
  const dt=Math.min(.033,(time-lastTime)/1000||0);
  lastTime=time;
  update(dt);
  draw();
  requestAnimationFrame(loop);
}

// Keep a readable in-game background visible before character selection.
draw();
