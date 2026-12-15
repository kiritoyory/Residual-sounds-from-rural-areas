using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Diagnostics;
class Echo:Form{
 string[] zones={"灰壳回廊","浸梦沼地","星蚀藏书窟","无渊裂隙","回响圣殿"},levels={"静谧观测","深空行察","残响沉渊"},names={"幼生畸变体","幻梦巡守","畸变学者残响","裂隙之眼","终焉畸变祭司"},people={"迷途巡视者","残书守灵","净光残影","失语祭司"};
 string[] relic={"校准棱镜","符文拓印板","静思铜徽","回响骨哨","雾纹披肩","归息石"};
 int[] pages={1,6,8,9,10,14,17};
 Bitmap[] bg=new Bitmap[5],art=new Bitmap[9];
 HashSet<Keys> held=new HashSet<Keys>();
 HashSet<string> flags=new HashSet<string>();
 Random rand=new Random();
 int hero,diff=1,r,checkpoint,hp=100,mind=100,deaths,lost,dir=1,air,coyote,buffer,dash,cd,ifr,attack,combo,chain,sense,focus,clock,tick,flash,stun,notice,drop,pose;
 int z{get{return r/4;}} int room{get{return r%4;}} bool girl{get{return hero==1;}}
 string mode="menu",msg="",line="",choice="",save,meta;
 float x=110,y=460,vx,vy,cam,runCycle;
 int takeoff, landing, airTurn, storyFrames, hitStop;
 int introFrame, introFade, skid, aspectTime;
 float cameraY;
 bool underground;
 int depth{get{return r==0?1370:r==5?1580:1790;}}
 int mouth{get{return r==0?570:r==12?206:240;}}
 bool hasPit{get{return r==0||r==5||r==12;}}
 void BuildPit(){
  if(!hasPit)return;
  Add(mouth-112,600,224,5);
  for(int i=1;600+i*128<depth-60;i++)
   Add(mouth-95+((i+z)%3)*155,600+i*128,190,5);
  Add(0,depth,W,6);
  Add(1010,depth-116,236,5);
  for(int i=1;depth-i*108>465;i++)Add(1460+i%2*185,depth-i*108,182,5);
  for(int i=0;i<3;i++){
   Spawn(760+360*i,depth-(i==1?116:0),false);
   foes.Last().kind=3+i;
  }
 }
 string PitAction(){
  if(!hasPit)return "";
  if(!underground)return Math.Abs(x-mouth)<36&&Math.Abs(y-460)<40?"下探沉井":"";
  if(Near(1750,depth))return "沿井索返回地面";
  if(!Has("well"+r)&&Near(1120,depth-116))return "触碰井底刻片";
  return "";
 }
 void UsePit(){
  if(!underground){
   underground=true;x=mouth;y=485;air=0;ground=false;vx=vy=0;
   waves.Clear();Say(r==0?"灰壳沉井":r==5?"淹没的根窟":"逆潮深井");
  }else if(x>1500){
   underground=false;cameraY=0;x=1750;y=460;ground=true;vx=vy=0;waves.Clear();
  }else{
   flags.Add("well"+r);hp=Math.Min(100,hp+25);Store();
   Talk(girl?"掌心的脉动总比我的心跳慢一拍。":"刻痕从井底开始。这里才是第一座观测台。");
  }
 }
 Bitmap storm;
 void MakeStorm(){
  // Periodic value noise gives the banks of low cloud an uninterrupted drift.
  int w=768,h=192;
  storm=new Bitmap(w,h);
  float[,] density=new float[w,h];
  var random=new Random(38);
  for(int cells=6;cells<=192;cells*=2){
   int rows=cells/2;
   float[,] noise=new float[cells,rows+1];
   for(int i=0;i<cells;i++)for(int j=0;j<=rows;j++)noise[i,j]=(float)random.NextDouble()-.5f;
   for(int px=0;px<w;px++)for(int py=0;py<h;py++){
    float u=px*cells/(float)w,v=py*rows/(float)h;
    int col=(int)u,row=(int)v,next=(col+1)%cells;
    float fx=Ease(u-col),fy=Ease(v-row);
    float a=noise[col,row]*(1-fx)+noise[next,row]*fx;
    float b=noise[col,row+1]*(1-fx)+noise[next,row+1]*fx;
    density[px,py]+=(a+(b-a)*fy)*(float)Math.Pow(6.0/cells,.68);
   }
  }
  for(int px=0;px<w;px++)for(int py=0;py<h;py++){
   float d=density[px,py],alpha=Ease(1.12f-py/(float)h+d*.69f);
   int shade=(int)(17+42*Clamp01(.42f-d));
   storm.SetPixel(px,py,Color.FromArgb((int)(224*alpha),shade,shade+5,shade+13));
  }
 }
 Bitmap cloudLayer;
 void DrawStorm(float speed){
  int width=(int)Math.Round(renderWidth*1.2);
  if(cloudLayer==null||cloudLayer.Width!=width){
   if(cloudLayer!=null)cloudLayer.Dispose();
   cloudLayer=new Bitmap(width,(int)(renderHeight*.76),System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var layer=Graphics.FromImage(cloudLayer)){
    layer.InterpolationMode=InterpolationMode.HighQualityBilinear;
    layer.DrawImage(storm,0,0,width,cloudLayer.Height);
   }
  }
  int shift=(int)((clock*speed+cam*.079f)*width/1152f)%width;
  int top=originY+(int)((-138+Math.Min(100,-cameraY*.18f))*renderHeight/540f);
  var saved=g.Save();g.ResetTransform();
  g.DrawImageUnscaled(cloudLayer,originX-shift,top);
  if(shift>width-renderWidth)g.DrawImageUnscaled(cloudLayer,originX+width-shift,top);
  g.Restore(saved);
 }

 int sceneFrame, sceneKind, sceneArt, mapZone, hurtLock, attackLength=16, attackWeapon, roll;
 string sceneLine;
 Action sceneComplete;
 static readonly string[] weaponNames={"刻骨短刃","潮骸长镰","盲星权杖","裂颅石锤","缄舌骨针","潜潮触鞭","蚀刻眼盘","缄钟残座"};
 static readonly string[] weaponNotes={"快速三连击","远距离横扫","发射单枚眼状共鸣弹","蓄势重击，打断普通敌人","极速刺击，第三击贯响","触肢扫过前后，覆盖近身","从不同高度放出三道游蚀光","敲击后让震波沿脚下传播"};
 static readonly int[] weaponSections={-1,4,9,14,1,7,13,17};
 static readonly int[] weaponX={0,1184,1275,1195,697,1660,703,1545};
 static readonly int[] weaponY={0,350,208,310,164,460,164,268};
 static readonly int[] returnRoutes={4,9,14,18};
 static readonly int[] returnSwitches={1715,1525,1500,1745};
 bool OwnWeapon(int id){return id==0||Has("weapon"+id);}
 int slotA{get{return SavedWeapon("a");}}
 int slotB{get{return SavedWeapon("bb");}}
 int activeSlot{get{return Has("activeB")?1:0;}}
 int weapon{get{return activeSlot==0?slotA:slotB;}}
 int SavedWeapon(string slotKey){
  for(int i=1;i<weaponNames.Length;i++)if(Has(slotKey+i)&&OwnWeapon(i))return i;
  return 0;
 }
 void AssignWeapon(int slotIndex,int id){
  string key=slotIndex==0?"a":"bb";
  for(int i=1;i<weaponNames.Length;i++)flags.Remove(key+i);
  if(id>0)flags.Add(key+id);
 }
 int bagCursor, attackFacing=1;

 const int IntroDuration=674;
 struct HeroPose {
  public float Lean, Hips, Stride, Tuck, Reach, Lift, Cloth;
  public HeroPose(float lean,float hips,float stride,float tuck,float reach,float lift,float cloth){
   Lean=lean;Hips=hips;Stride=stride;Tuck=tuck;Reach=reach;Lift=lift;Cloth=cloth;
  }
 }
 int opening, openingFrame, dive, bounce, trialSection=-1, trialTime, trialStep;
 readonly List<Spark> sparks=new List<Spark>();
 sealed class Spark {public float X,Y,VX,VY;public int Life;public Color Tint;}
 struct Trial {
  public int Section,X,Y;
  public int[] Nodes;
  public Trial(int section,int x,int y,params int[] nodes){Section=section;X=x;Y=y;Nodes=nodes;}
 }
 static readonly int[] firstBells={683}, marshBells={720,1290}, riftBells={581,1200}, noBells=new int[0];
 static readonly Trial[] trials={
  new Trial(4,396,460,510,375,741,305,970,410,1196,350),
  new Trial(9,360,460,744,164,1145,158,1526,268),
  new Trial(13,365,460,525,430,750,370,979,450,1205,395)
 };
 Trial CurrentTrial {get{return trials.FirstOrDefault(t=>t.Section==r);}}
 bool TrialActive {get{return trialSection==r&&trialTime>0;}}
 bool Equipped(string id){return Has(id);}

 static readonly Color[] flesh={Color.FromArgb(55,80,73),Color.FromArgb(61,54,88),Color.FromArgb(77,69,80)};
 static readonly Color[] glow={Color.FromArgb(157,223,173),Color.FromArgb(170,179,239),Color.FromArgb(237,172,199)};
 string story="";
 const int W=1980;
 bool ground=true;
 struct Tile{public int x,y,w,k; public Tile(int a,int b,int c,int d){x=a;y=b;w=c;k=d;}}
 sealed class Section {
  public readonly List<Tile> Tiles=new List<Tile>();
  public readonly List<Enemy> Enemies=new List<Enemy>();
  public readonly List<Wave> Waves=new List<Wave>();
 }
 readonly Section[] sections=new Section[20];
 List<Tile> tiles {get{return sections[r].Tiles;}}
 List<Enemy> foes {get{return sections[r].Enemies;}}
 List<Wave> waves {get{return sections[r].Waves;}}
 class Enemy{public float x,y,home,aim;public int life,max,t,hit,kind,heading=1,move,reveal;public bool boss,mimic;}

 class Wave{public float x,y,v,w;public int age,kind;}

 int count{get{return pages.Count(i=>Has("p"+i));}}
 bool Has(string a){return flags.Contains(a);}
 bool clear{get{return Has("b"+z);}}
 bool visible{get{return sense>0||Has("s"+r);}}
 string slot{get{return Path.Combine(save,hero+".txt");}}
 string data{get{return hero+" "+diff+" "+checkpoint+" "+hp+" "+mind+" "+deaths+" "+lost+" "+string.Join(" ",flags);}}
 void Store(){
 if(test)return;
 try{File.WriteAllText(slot+".tmp",data);if(File.Exists(slot))File.Replace(slot+".tmp",slot,null);else File.Move(slot+".tmp",slot);}
 catch(IOException){Say("存档写入失败");}
 }
 void LoadRun(bool resume){
 flags.Clear();hp=mind=100;deaths=lost=checkpoint=0;
 if(resume){var a=File.ReadAllText(slot).Split(' ');diff=int.Parse(a[1]);checkpoint=int.Parse(a[2]);hp=int.Parse(a[3]);mind=int.Parse(a[4]);deaths=int.Parse(a[5]);lost=int.Parse(a[6]);flags.UnionWith(a.Skip(7));}
 EnterRoom(checkpoint,false);Store();
 if(!resume){Say("");introFrame=0;mode="intro";}
 }
 void Add(int a,int b,int c,int k=0){tiles.Add(new Tile(a,b,c,k));}
 void Spawn(int a,int b,bool boss){
 int n=boss?new[]{5,12,16,8,22}[z]:z>=3?4:3;
 int kind=boss?z:(r+a/100)%3;
 foes.Add(new Enemy{x=a,home=a,y=b,life=n,max=n,boss=boss,kind=kind});
 }
 void EnterRoom(int id,bool back){
 underground=false;
 cameraY=0;aspectTime=0;introFade=skid=0;opening=openingFrame=dive=bounce=0;trialSection=-1;trialTime=trialStep=0;sparks.Clear();
 sceneComplete=null;roll=hurtLock=0;
 mode="play";x=back?1890:105;y=460;cam=Math.Max(0,Math.Min(sections.Length*W-960,id*W+x-425));ground=true;dir=back?-1:1;
 vx=vy=runCycle=0;attack=air=drop=buffer=cd=dash=focus=sense=stun=chain=pose=tick=takeoff=landing=airTurn=storyFrames=hitStop=0;ifr=45;
 for(r=0;r<sections.Length;r++){
 sections[r]=new Section();
 BuildSection();
 }
 r=id;
 Arrive();
 }
 void BuildSection(){
 BuildPit();
 BuildHeights();
 if(r==0){
  Add(0,460,755);
  Add(401,366,132);Add(565,278,170);Add(776,237,150);
  Add(783,437,120);Add(926,391,173);Add(1132,424,166);
  Add(1280,336,146);Add(1463,281,136);Add(1635,351,152);
  Add(1350,460,630);
  Spawn(1207,424,false);
  return;
 }
 if(room==3){
 Add(0,460,W);Add(500,340,165);Add(1300,340,165);
 if(!clear)Spawn(1150,460,true);
 }else{
 Add(0,460,420);Add(1590,460,390);
 int[][] paths={new[]{430,370,450,395,430},new[]{375,305,410,350,430},new[]{445,390,310,400,340},new[]{360,430,350,280,380},new[]{405,310,400,310,420}};
 var path=paths[(z*2+room)%5];
 for(int j=0;j<5;j++){
 int pos=475+j*226;int h=path[j];
 Add(pos,h,172-z*9,j==(r%3+1)&&r>0?1:0);
 if(j==0||j==4&&z>0)Spawn(pos+70,h,false);
 }
 Add(295,343,125);Add(455,228,123);Add(655,164,145);
 Add(874,190,128,2);Add(1090,158,148);Add(1310,198,128,2);Add(1510,268,115);
 if(room==2)Spawn(1150,158,false);
 if(r==5||r==11||r==16){
  Spawn(333,460,false);
  foes[foes.Count-1].mimic=true;
 }
 if(r==4){Add(906,410,130);Add(1135,350,135);Add(1330,290,104);Add(1485,365,120);}
 if(r==18){Add(494,350,150);Add(711,283,90,2);Add(916,239,123,2);Add(1136,282,115);Add(1375,335,117);}
 int route=Array.IndexOf(returnRoutes,r);
 if(route>=0){
  int far=returnSwitches[route];
  if(r==14){Add(1350,385,185);Add(1480,460,500);}
  if(r==9)Add(1480,460,500);
  if(r==4||r==18)Add(far-50,460,230);
  for(int start=423;start<1590;start+=156)Add(start,460,157,3);
 }
 if(r==9){Add(815,196,98);Add(1231,208,100);}
 if(r==14){Add(542,405,95);Add(1164,310,85);}
 if(r==13){Add(460,430,130);Add(690,370,135);Add(918,450,135);Add(1150,395,135);}

 }
 }
 bool Blocked(int section){
 int segment=section%4;
 return (segment==3&&!Has("b"+section/4))||
        (segment==2&&(!Has("s"+section)||(section==18&&!Has("n4"))));
 }
 static readonly int[] heights={0,5,8,12,16};
 static readonly string[] shrines={"断拱钟楼","悬根栈道","倒悬书庭","无底星井","双光穹顶"};
 static readonly int[][] climbs={
  new[]{830,650,480,310,480,650,820,990,1160},
  new[]{730,560,390,560,730,900,1070,900,730},
  new[]{730,900,1070,1240,1070,900,730,560,390},
  new[]{730,560,390,560,730,900,1070,1240,1410},
  new[]{730,900,1070,900,730,560,730,900,1070}
 };
 int Summit(int zone){return climbs[zone][8];}
 const int summitY=-690;
 void BuildHeights(){
  if(heights[z]!=r)return;
  int[] path=climbs[z];
  for(int i=1;i<=8;i++){
   int top=ClimbHeight(z,i);
   int width=i==8?242:184;
   Add(path[i]-width/2,top,width,4);
  }
  // The second branch rejoins the ascent from the opposite side.
  int spur=z==2||z==4?1530:1250;
  for(int n=0;n<5;n++){
   int branchX=spur-185*n;
   if(Math.Abs(branchX-path[n+2])>170)Add(branchX-76,ClimbHeight(z,n+2),152,4);
  }
 }
 int ClimbHeight(int zone,int step){return summitY+(8-step)*(zone==0?117:108);}
 bool OnSummit(){return heights[z]==r&&Near(Summit(z),summitY);}
 void VisitSummit(){
  if(flags.Add("high"+z)){
   hp=100;mind=Math.Min(100,mind+15);
   string[] echoes=girl?
    new[]{"断钟里没有钟舌。可当我屏住呼吸，钟里仍有一口气。","树根抓住了空荡荡的斗篷。有人在这里等了很久。","纸背上有浅浅的指痕。那个人把一句告别擦掉了。","这阵风从井底吹来，带着翻书声。","吊坠的另一边，也传来一声心跳。"}:
    new[]{"钟楼顶端刻着一行小字。观测开始后，切勿回应第二声钟鸣。","树根沿星轨逆向生长。水下埋着观测台的底座。","书架的编号在这里折返。两卷手稿共用一个封底。","井壁上留着一串足迹。刻度每隔一步就消失一格。","穹顶有两个焦点，观测台却只有一把椅子。"};
   Talk(echoes[z]);Store();return;
  }
  mode="map";mapZone=z;
 }
 void TravelToSummit(){
  if(!Has("high"+mapZone))return;
  int destination=mapZone;
  EnterRoom(heights[destination],false);
  x=Summit(destination);y=summitY;cameraY=y-308;
  cam=r*W+x-460;
  Say(shrines[destination]);
 }
 void Arrive(){
 flags.Add("map"+r);
 if(room==0)Say(zones[z]);
 if(r==12&&flags.Add("trace")){
  StartScene(1,-2,girl?"一页观测记录飘过。另一条路上，有人与我同行。":"灰尘里留下纤细的足迹。此地留存不属于观测者的温柔执念。",null);
 }
 }
 void Narrate(string text){story=text;storyFrames=290;}
 void MoveAcross(float next){
 int before=r;
 CrossBoundary(next);
 if(before!=r){sparks.Clear();dive=0;if(trialSection==before){trialSection=-1;Say("挑战中断 · 可返回铃碑重试");}}
 }
 void CrossBoundary(float next){
 if(next>=W&&(r==sections.Length-1||Blocked(r))){x=W-16;vx=0;return;}
 if(next>=W){r++;x=next-W;Arrive();return;}
 if(next<0&&(r==0||Blocked(r-1))){x=16;vx=0;return;}
 if(next<0){r--;x=W+next;Arrive();return;}
 x=next;
 }
 void TriggerStory(){
 if(r==0){
  if(opening==0&&x>190&&!Has("sawWatcher")){opening=1;openingFrame=0;Say("");}
  if(opening==2&&x>380){opening=3;openingFrame=0;Narrate(girl?"那只眼睛眨了一下。地上却多了一串人的脚印。":"台阶上没有脚印。墨迹却正往台阶上爬。");}
 }

 if(r==18&&!Has("n4")&&x>280&&x<425&&y>=295){PriestScene();return;}
 if(room==3&&!clear&&x>650&&flags.Add("intro"+z)){
 StartScene(2,z==1?6:z==2?7:z==4?8:-1,names[z]+"   ·   "+new[]{"红光收紧时闪避，再趁它收招出手。",girl?"水面上，脚步声又折返了。":"倒影里，所有公式都在逆流。",girl?"我没能留住离去的人。":"最后一行记录还未完成。","别让裂隙夺走你的落脚点。",girl?"你的缺失，在另一条时间线。":"真理从不该孤身承受。"}[z],null);
 }
 }
 void Say(string s){msg=s;notice=145;}
 void Talk(string s,string c=""){line=s;choice=c;mode="talk";}
 void PriestScene(){StartScene(3,5,girl?"两道光穿过祭台。她下意识地伸出手。":"祭司举起星盘，光芒随即一分为二。",NPC);}
 void NPC(){Talk(new[]{"",girl?"巡视者回过头，水面闪过陌生背影。":"巡视者在丈量一条消失的路。",girl?"你不是寻书的，你是寻人。":"当年有人放弃记录，选择追寻自我。","净光托住散落的记忆。",girl?"两道光背向远去，永世别离。":"祭司分离星辰阵列，记录只留下理性。"}[z],"npc");}
 void Record(string s){if(!test)File.AppendAllText(Path.Combine(save,"history.txt"),DateTime.Now+" "+(girl?"伊琳":"艾瑟")+" "+zones[z]+" "+s+"\r\n");}
 void Mind(int n){
 mind=Math.Min(100,mind+(int)Math.Round(n*(n<0?new[]{.7,1,1.25}[diff]:1)));
 if(mind<=0){mind=40;lost++;Record("识值归零 "+line);var a=pages.Where(i=>Has("p"+i)).ToArray();if(a.Length>0)flags.Remove("p"+a[rand.Next(a.Length)]);Talk("声音逐渐远去……记忆散落在来路。识值回弹至 40。");}
 Store();
 }
 void Decide(bool good){
 mode="play";
 if(choice=="end"){
 bool perfect=good&&count==7&&lost<=1&&deaths<=3&&Has("g1")&&Has("g2")&&Has("g4")&&(!girl||Has("n3"));
 int k=hero*3+(!good?1:perfect?2:0);
 string title=new[]{"缄默封卷 · 独自安稳","星骸归寂 · 孤独消融","师承余明 · 学者完美","无名远行 · 新生独旅","潮间沉影 · 永世遗落","自我成形 · 旅人完美"}[k];
 if(!meta.Contains(k.ToString()))meta+=k;
 if(!test)File.WriteAllText(Path.Combine(save,"stars"),meta);
 line=perfect&&meta.Contains("2")&&meta.Contains("5")?"双星归位 · 余音相逢":title;mode="end";Record(line);return;
 }
 if(choice=="tune"){SetEcho(good);return;}
 if(choice!="npc")return;
 flags.Add("n"+z);if(good)flags.Add("g"+z);
 int n=(good?(girl?new[]{0,12,10,0,25}:new[]{0,10,15,0,25}):(girl?new[]{0,-8,-12,0,-30}:new[]{0,-18,-20,0,-30}))[z];
 Mind(n);Say("识值 "+(n>0?"+":"")+n);
 }

bool Near(float a,float b){return Math.Abs(a-x)<68&&Math.Abs(b-y)<68;}
 bool npc{get{return room==0&&z>0&&z<4&&(z!=3||count>=4&&lost<2);}}
 int relicId{get{return Array.IndexOf(new[]{10,13,18,7,13,18},r,hero*3,3);}}
 int rx{get{return r==7?1720:girl&&r==13?320:720;}}
 int ry{get{return rx==720?164:460;}}
 bool treasure{get{return relicId>=0&&!Has("t"+relicId)&&(r!=18||Has("g4"));}}
 bool page{get{return pages.Contains(r)&&!Has("p"+r);}}
 bool locked{get{return Blocked(r);}}
 string ActionAt(){
 if(PitAction()!="")return PitAction();
 if(underground)return "";
 if(OnSummit())return Has("high"+z)?"回望其他高处":"聆听 · "+shrines[z];
 int pickup=Array.IndexOf(weaponSections,r);
 if(pickup>0&&!OwnWeapon(pickup)&&Near(weaponX[pickup],weaponY[pickup]))return "拾取 "+weaponNames[pickup];
 int shortcut=Array.IndexOf(returnRoutes,r);
 if(shortcut>=0&&!Has("bridge"+r)&&Near(returnSwitches[shortcut],460))return "放下回程桥";
 string extra=ExtraAction();if(extra!="")return extra;
 if(r==18&&!Has("n4")&&Near(325,460))return "聆听仪式";
 if(Near(100,460))return "稳定锚点 · 休息存档";
 if(npc&&Near(302,460))return people[z-1];
 if(page&&Near(1150,158))return girl?"聆听残页":"解读手稿";
 if(treasure&&Near(rx,ry))return relic[relicId];
 if(room==2&&Near(1525,268)&&!Has("s"+r))return "解除封印";
 if(r==19&&x>1820&&!locked)return "走向星光";
 return "";
 }
 void Use(){
 if(PitAction()!=""){UsePit();return;}
 string a=ActionAt();if(a=="")return;pose=26;
 if(OnSummit()){VisitSummit();return;}
 int pickup=Array.IndexOf(weaponSections,r);
 if(pickup>0&&!OwnWeapon(pickup)&&Near(weaponX[pickup],weaponY[pickup])){
  flags.Add("weapon"+pickup);
  if(slotB==0)AssignWeapon(1,pickup);
  Say("获得 "+weaponNames[pickup]+"  ·  B 配装 / Q 切换");Store();return;
 }
 int shortcut=Array.IndexOf(returnRoutes,r);
 if(shortcut>=0&&!Has("bridge"+r)&&Near(returnSwitches[shortcut],460)){
  flags.Add("bridge"+r);Burst(returnSwitches[shortcut],411,gold,18);
  Say("回程桥已放下");Store();return;
 }
 if(UseExtra())return;
 if(r==19&&x>1820){Talk(girl?"放下执念，还是执着溯源？":"封存真相，还是强行阅览？","end");return;}
 if(r==18&&!Has("n4")&&Near(325,460)){PriestScene();return;}
 if(Near(100,460)){hp=100;checkpoint=r;flags.Add("anchor"+r);Store();Say("锚点已稳定   ·   肉身恢复，进度已保存");return;}
 if(npc&&Near(302,460)){
 if(Has("n"+z)){Say("残响已经安静下来");return;}
 if(z==3){flags.Add("n3");mind=100;StartScene(1,4,girl?"光里有一张温暖的侧脸。":"最后的缺页藏在圣殿高处。",null);Store();}else{int portrait=z==1?2:3;StartScene(0,portrait,girl?"陌生的脚步在雾里顿了一下。":"残响抬头，仿佛正等着有人翻开这页。",NPC);}return;}
 if(page&&Near(1150,158)){
 flags.Add("p"+r);Talk((girl?new[]{"潮水退去，有人还在等。","脚印旁空着一个位置。","纸上残留指尖的温度。","他写下了我的名字吗？","那个人没有回头。","原来我们走在同一条路上。","这次，我要自己选择。"}:new[]{"灰壳纪年终止于第一场潮汐。","观测者的字迹开始扭曲。","无名潮没有意志。","导师申请中止观测。","祭司将执念存入两颗星辰。","另一行足迹没有观测编号。","两条时间线在出口交汇。"})[Array.IndexOf(pages,r)]);Mind(girl||Has("t0")?0:-9);return;}
 if(treasure&&Near(rx,ry)){flags.Add("t"+relicId);Say("获得  ·  "+a);Store();return;}
 flags.Add("s"+r);Say("封印解除   ·   上层通路已稳定");Store();
 }
 string ExtraAction(){
  if(r==0&&Near(856,237)&&!Has("tuned"))return "拾起眼睛留下的残响";
  Trial trial=CurrentTrial;
  if(trial.Section==r&&r!=0&&Near(trial.X,trial.Y)&&!TrialActive&&!Has("trial"+r))return "敲响铃碑 · " + (r==13?"闪避试炼":r==9?"观星试炼":"追火试炼");
  return "";
 }
 bool UseExtra(){
  string action=ExtraAction();
  if(action=="")return false;
  if(r==0){Talk("眼睛消失的地方留着两道刻痕。触碰其中一道。","tune");return true;}
  trialSection=r;trialStep=0;trialTime=r==9?1320:r==13?720:1000;
  Say(r==9?"按 L 显出三道星火，再按顺序触碰":r==13?"穿过红色刻痕时按 K 闪避":"追上四道依次亮起的冷火");
  return true;
 }
 void SetEcho(bool blades){
  flags.Add("tuned");
  flags.Remove(blades?"echoStep":"echoBlade");
  flags.Add(blades?"echoBlade":"echoStep");
  Say(blades?"回锋 · 第三击释放一道余刃":"浮羽 · 下斩回弹可立即重置闪避");
  Store();
 }
 void UpdateExtras(){
  if(r==0&&opening>0){
   openingFrame++;
   if(opening==1&&openingFrame==47){
    opening=2;
    Narrate("……它刚才在看你。");
    Burst(385,201,ice,15);
   }
   if(opening==3&&openingFrame==62){opening=4;flags.Add("sawWatcher");Store();}
  }
  for(int i=sparks.Count-1;i>=0;i--){
   Spark particle=sparks[i];particle.X+=particle.VX;particle.Y+=particle.VY;particle.VY+=.15f;
   if(--particle.Life<=0)sparks.RemoveAt(i);
  }
  if(!TrialActive)return;
  if(--trialTime==0){trialSection=-1;Say("铃声散去 · 可返回铃碑重试");return;}
  Trial trial=CurrentTrial;
  int tx=trial.Nodes[trialStep*2],ty=trial.Nodes[trialStep*2+1];
  if(Math.Abs(tx-x)>48||Math.Abs(ty-y)>60)return;
  if(r==9&&sense<=0||r==13&&dash<=0)return;
  Burst(tx,ty-30,ice,13);
  if(++trialStep<trial.Nodes.Length/2)return;
  flags.Add("trial"+r);mind=Math.Min(100,mind+25);hp=Math.Min(100,hp+30);trialSection=-1;
  if(!Has("tuned")){
   Talk("铃声唤出了两段残响，选择一道刻进手记。","tune");
  }else Say("试炼完成 · "+TrialReward(r));
  Store();
 }
 static string TrialReward(int section){
  if(section==4)return "追火刻痕 · 空中转向更灵活";
  if(section==9)return "观星刻痕 · 感知持续时间延长";
  return "闪避刻痕 · 闪避冷却缩短";
 }
 void Burst(float px,float py,Color tint,int n){
  for(int i=0;i<n;i++){
   float angle=i*6.2832f/n;
   sparks.Add(new Spark{X=px,Y=py,VX=(float)Math.Cos(angle)*(2+i%4),VY=(float)Math.Sin(angle)*(2+i%4),Life=16+i%13,Tint=tint});
  }
 }
 void Press(Keys k){
 if(!held.Add(k))return;
 if(k==Keys.F9){Survey();return;}
 if(k==Keys.F8){
  muted=!muted;
  if(muted&&music!=null)foreach(var player in music)if(player!=null)player.Volume=0;
  if(mode=="play")Say(muted?"音乐已静音":"音乐已开启");
  return;
 }
 if(k==Keys.F11){bool wide=FormBorderStyle==FormBorderStyle.None;WindowState=FormWindowState.Normal;FormBorderStyle=wide?FormBorderStyle.Sizable:FormBorderStyle.None;if(!wide)WindowState=FormWindowState.Maximized;return;}
 bool ok=k==Keys.Enter||k==Keys.E;
 if(mode=="menu"){
 if(k==Keys.A||k==Keys.D||k==Keys.Left||k==Keys.Right)hero=1-hero;
 if(k==Keys.W||k==Keys.Up)diff=(diff+2)%3;
 if(k==Keys.S||k==Keys.Down)diff=(diff+1)%3;
 if(ok)LoadRun(File.Exists(slot));
 if(k==Keys.N)mode="confirm";
 if(k==Keys.Escape)Close();return;}
 if(mode=="confirm"){if(ok)LoadRun(false);else mode="menu";return;}
 if(mode=="intro"){if(ok||k==Keys.Space||k==Keys.Escape)FinishIntro();return;}
 if(mode=="scene"){if(ok||k==Keys.Space||k==Keys.Escape)EndScene();return;}
 if(mode=="end"){if(ok)mode="menu";return;}
 if(mode=="talk"){if(choice==""&&(ok||k==Keys.Space))Decide(true);else if(choice!=""&&(k==Keys.D1||k==Keys.D2))Decide(k==Keys.D1);return;}
 if(k==Keys.Escape){mode=mode=="play"?"pause":"play";return;}
 if(k==Keys.M){if(mode=="map")mode="play";else{mapZone=z;mode="map";}return;}
 if(k==Keys.B||k==Keys.I){if(mode=="bag")mode="play";else{bagCursor=weapon;mode="bag";}return;}
 if(mode=="map"){
  if(ok&&Has("high"+mapZone)&&(OnSummit()||Near(100,460))){TravelToSummit();return;}
  if(k==Keys.Left||k==Keys.A)mapZone=(mapZone+4)%5;
  if(k==Keys.Right||k==Keys.D)mapZone=(mapZone+1)%5;
  return;
 }
 if(mode=="bag"){
  if(k==Keys.Up||k==Keys.W)bagCursor=(bagCursor+weaponNames.Length-1)%weaponNames.Length;
  if(k==Keys.Down||k==Keys.S)bagCursor=(bagCursor+1)%weaponNames.Length;
  if(OwnWeapon(bagCursor)&&(k==Keys.D1||k==Keys.D2)){AssignWeapon(k==Keys.D1?0:1,bagCursor);Store();}
  if(Has("tuned")&&(k==Keys.D3||k==Keys.D4))SetEcho(k==Keys.D3);
  return;
 }
 if(mode=="play"&&k==Keys.Q){
  if(activeSlot==0)flags.Add("activeB");else flags.Remove("activeB");
  chain=0;Say(weaponNames[weapon]);Store();return;
 }
 if(mode=="pause"){if(Has("tuned")&&k==Keys.D1)SetEcho(true);if(Has("tuned")&&k==Keys.D2)SetEcho(false);if(k==Keys.Q){Store();mode="menu";}return;}
 if(k==Keys.E){Use();return;}
 if(JumpKey(k))buffer=8;
 if((k==Keys.K||k==Keys.ShiftKey)&&cd<=0){roll=10;attack=0;dash=11;ifr=Math.Max(ifr,girl?25:14);cd=(Has("t4")?28:girl?40:50)-(Has("trial13")?8:0);vy=0;}
 if(k==Keys.L&&focus<=0){sense=(girl?160:245)+(Has("trial9")?70:0);focus=Has("t1")?160:320;Say(girl?"共鸣聆听 · 隐路显现":"屏息凝视 · 幻象静止");}
 }
 static bool JumpKey(Keys key){return key==Keys.Space||key==Keys.W||key==Keys.Up;}
 void Release(Keys key){
 held.Remove(key);
 if(mode=="play"&&JumpKey(key)&&!held.Any(JumpKey)&&vy<-5.5f)vy=-5.5f;
 }
 void Hurt(int n){
 if(ifr>0)return;
 hp-=(int)Math.Round(n*new[]{.8,1,1.25}[diff]);ifr=64;flash=12;hurtLock=12;attack=0;dive=0;vx=-dir*5;vy=-4;stun=7;
 }
 int TileHeight(Tile t){return t.y+(t.k==1?(int)(32*Math.Sin(tick*.032)):0);}
 int phase{get{return (tick+17*r)%150;}}
 void StartScene(int kind,int portrait,string caption,Action complete){
  sceneFrame=0;sceneKind=kind;sceneArt=portrait;sceneLine=caption;sceneComplete=complete;
  mode="scene";
 }
 void EndScene(){
  if(sceneKind==3||sceneKind==1&&z==3)aspectTime=600;
  Action complete=sceneComplete;
  mode="play";sceneComplete=null;ifr=Math.Max(ifr,24);
  if(complete!=null)complete();
  Store();
 }
 void FinishIntro(){
  mode="play";introFade=24;
  Narrate(girl?"伊琳 · 迷途旅人":"艾瑟 · 观测学者");
 }
 void Step(){
 clock++;
 if(mode=="scene"){if(++sceneFrame>=192)EndScene();return;}
 if(mode=="intro"){if(++introFrame>=IntroDuration)FinishIntro();return;}
 if(mode!="play")return;
 if(introFade>0)introFade--;
 if(aspectTime>0)aspectTime--;
 if(skid>0)skid--;
 if(roll>0)roll--;if(hurtLock>0)hurtLock--;
 if(hitStop>0)hitStop--;
 if(girl||sense<=0)tick++;
 takeoff--;landing--;airTurn--;storyFrames--;
 dive--;bounce--;ifr--;attack--;cd--;dash--;chain--;sense--;focus--;notice--;flash--;drop--;pose--;stun--;
 int d=(held.Contains(Keys.D)||held.Contains(Keys.Right)?1:0)-(held.Contains(Keys.A)||held.Contains(Keys.Left)?1:0);
 if(d!=0&&dash<=0&&!(attackWeapon==3&&attack>attackLength-10)){if(ground&&vx*d< -2.5f)skid=7;dir=d;}
 if(ground)coyote=6;else coyote--;
 if(buffer-->0&&dash<=0){
 if((held.Contains(Keys.S)||held.Contains(Keys.Down))&&ground&&(y<460||underground&&y<depth)){buffer=0;drop=10;y+=5;ground=false;coyote=0;}
 else if(coyote>0||air==0){buffer=0;bool second=coyote<=0;if(second)air++;coyote=0;vy=second?-11.5f:-12.8f;takeoff=second?0:7;airTurn=second?18:0;ground=false;}
 else buffer=Math.Max(0,buffer);
 }
 if(dash>0){vx=dir*14;vy=0;}
 else{
  if(stun<=0){
   float speed=(girl?6.35f:6.05f)*d;
   vx+=(speed-vx)*(ground?1:Has("trial4")?.84f:.67f);
   if(Math.Abs(vx)<.1f)vx=0;
  }
  vy=Math.Min(17,vy+(vy>1?.78f:vy< -2?.53f:.35f));
 }
 bool wasGrounded=ground;
 if(underground)x=Math.Max(35,Math.Min(W-35,x+vx));else MoveAcross(x+vx);
 float old=y,impact=vy;y+=vy;ground=false;
  if(underground&&y<=460){underground=false;waves.Clear();}
 foreach(var t in tiles){
 int h=TileHeight(t);
 if(underground!=(t.k>=5)||t.k==2&&!visible||t.k==3&&!Has("bridge"+r)||drop>0&&t.k!=6&&h!=460)continue;
 if(x>=t.x-9&&x<t.x+t.w+9&&old<=h+(t.k==1?4:2)&&y>=h-1&&vy>=0){y=h;ground=true;air=0;vy=0;}
 }
 if(ground){runCycle+=Math.Abs(vx)*.062f;if(!wasGrounded&&impact>3)landing=9;}
 float verticalTarget=underground?Math.Min(y-258,depth-436):Math.Min(0,y-298);
 cameraY+=(verticalTarget-cameraY)*.13f;
 if(!underground&&y>580){ifr=0;Hurt(18);x=120;y=460;vx=vy=0;ground=true;air=0;cameraY=0;}
 if(!underground)TriggerStory();
 if(mode!="play")return;
 UpdateExtras();if(mode!="play")return;
 if(dive>0&&(vy>0||ground)){
  Enemy struck=foes.FirstOrDefault(f=>CanStrike(f)&&Math.Abs(x-f.x)<43&&y>=f.y-64&&y<=f.y-3);
  bool bell=BellPads(r).Any(px=>Math.Abs(x-px)<49&&y>=PadY(r,px)-45&&y<=PadY(r,px)+11);
  if(struck!=null||bell){
   if(struck!=null)DamageEnemy(struck,2);
   dive=0;air=0;coyote=0;vy=-14;ground=false;bounce=18;
   if(Equipped("echoStep"))cd=0;
   Burst(x,y,gold,14);
  }else if(ground){dive=0;Burst(x,y-3,gold,9);}
 }

 if(!underground&&room!=3&&r>0&&phase>=116&&Math.Abs(x-1000)<41&&y>220)Hurt(13);
 if(attackWeapon==3&&attackLength==34&&attack==24&&dive<=0)ResolveWeaponHit();
 if(held.Contains(Keys.J)&&attack<=0&&dash<=0&&hurtLock<=0){
 if(!ground&&(held.Contains(Keys.S)||held.Contains(Keys.Down))){attackLength=23;attackWeapon=weapon;dive=22;attack=23;vy=Math.Max(vy,8);}
 else{
 StartWeaponAttack();
 }}
 foreach(var blade in waves.Where(w=>w.kind>=3&&w.age<WeaponWaveLife(w.kind))){
  var target=foes.FirstOrDefault(f=>f.life>0&&CanStrike(f)&&Math.Abs(f.x-blade.x)<blade.w+16&&Math.Abs(f.y-(blade.kind==6?10:38)-blade.y)<(blade.kind==6?30:48));
  if(target!=null){DamageEnemy(target,blade.kind==4||blade.kind==6?2:1);blade.age=60;}
 }
 FinishFoes();

 foreach(var foe in foes)UpdateEnemy(foe);
 foreach(var wave in waves){
  if(wave.kind>=3||girl||sense<=0){wave.x+=wave.v;wave.age++;}
  float height=wave.kind==1?y-38:y-12;
  if(wave.kind<3&&Math.Abs(x-wave.x)<wave.w+10&&(wave.kind==2?y>240:Math.Abs(height-wave.y)<(wave.kind==1?40:27)))Hurt(16);
 }
 waves.RemoveAll(w=>w.age>=(w.kind>=3?WeaponWaveLife(w.kind):w.kind==2?15:w.kind==0?38:150));
 if(hp<=0){deaths++;Record("肉身崩塌");hp=100;EnterRoom(checkpoint,false);Store();Say("肉身重塑 · 已返回锚点");}
 cam+=(Math.Max(0,Math.Min(sections.Length*W-960,r*W+x-425))-cam)*.11f;
 }

 static int[] BellPads(int section){return section==0?firstBells:section==7?marshBells:section==14?riftBells:noBells;}
 static int PadY(int section,int px){return section==0?278:section==7?460:px==581?405:310;}
 bool CanStrike(Enemy foe){return !foe.mimic||foe.reveal>0||sense>0;}
 static int WeaponWaveLife(int kind){return kind==4?38:kind==5?26:kind==6?31:20;}
 void StartWeaponAttack(){
  attackWeapon=weapon;attackFacing=dir;
  combo=chain>0?(combo+1)%3:0;
  attackLength=attackWeapon==3?34:attackWeapon==1||attackWeapon==5?24:attackWeapon==2?27:attackWeapon==4?12:attackWeapon==6?34:attackWeapon==7?32:combo==2?24:16;
  attack=attackLength;chain=53;
  if(attackWeapon==2){
   waves.Add(new Wave{x=x+dir*35,y=y-45,v=dir*9,w=16,kind=4});
   return;
  }
  if(attackWeapon==6){
   for(int i=-1;i<=1;i++)waves.Add(new Wave{x=x+dir*(38-i*i*15),y=y-47+i*39,v=dir*(8-i*i*2),w=17,kind=5});
   return;
  }
  if(attackWeapon==7){
   waves.Add(new Wave{x=x+dir*35,y=y-10,v=dir*8,w=31,kind=6});
   return;
  }
  if(attackWeapon!=3)ResolveWeaponHit();
 }
 void ResolveWeaponHit(){
  int reach=attackWeapon==1?188:attackWeapon==3?120:attackWeapon==4?91:attackWeapon==5?149:combo==2?158:124;
  foreach(var foe in foes){
   if(foe.life<=0||!CanStrike(foe)||(foe.x-x)*attackFacing<(attackWeapon==5?-110:-36)||Math.Abs(foe.x-x)>=reach||Math.Abs(foe.y-y)>=106)continue;
   int damage=attackWeapon==3?3:combo==2||!girl&&sense>0?2:1;
   DamageEnemy(foe,damage);
   if(attackWeapon==3&&!foe.boss)foe.t=0;
   if(!ground&&vy>0){vy=-7;air=0;}
  }
  if(combo==2&&Equipped("echoBlade"))waves.Add(new Wave{x=x+attackFacing*74,y=y-46,v=attackFacing*11,w=23,kind=3});
 }
 void DamageEnemy(Enemy foe,int damage){
  foe.life-=damage;foe.hit=11;hitStop=damage>1?4:2;
  if(!foe.boss)foe.x=Math.Max(foe.home-65,Math.Min(foe.home+65,foe.x+dir*(damage>1?21:11)));
  Burst(foe.x,foe.y-46,foe.mimic?Color.Plum:ice,damage>1?9:5);
 }
 void FinishFoes(){
  Enemy f=foes.FirstOrDefault(enemy=>enemy.boss&&enemy.life<=0);
  if(f!=null){flags.Add("b"+z);waves.Clear();Store();Narrate(new[]{"回廊尽头，空间轻轻折起。",girl?"水中映出少年背影，转瞬即逝。":"陌生的执念滞留在公式之间。",girl?"他转过身来，又消失在书页之间。":"传承不要断绝。","两道光指向同一座圣殿。",girl?"终于，我听清了自己的声音。":"仪式已经停止。最后一卷还在。"}[z]);}
  foes.RemoveAll(foe=>foe.life<=0);
 }
 int AttackPeriod(Enemy foe){return foe.boss?(foe.life*2<=foe.max?86:120):130+foe.kind*8;}
 int EnemyPattern(Enemy foe){
  if(foe.mimic)return 2;
  if(!foe.boss)return foe.kind;
  if(z==4)return foe.move%3;
  if(z==3)return 2;
  if(z==2)return foe.move%2==0?2:1;
  return z==1&&foe.move%2==0?1:0;
 }
 void UpdateEnemy(Enemy foe){
  if(underground!=(!foe.boss&&foe.kind>=3))return;
  if(underground){UpdatePitEnemy(foe);return;}
  foe.hit--;
  if(foe.mimic){
   if(foe.reveal==0&&Math.Abs(foe.x-x)>156&&sense<=0)return;
   if(foe.reveal==0){Burst(foe.x,foe.y-30,Color.Plum,12);foe.t=72;}
   foe.reveal=1;
  }
  if(Math.Abs(foe.x-x)>680||sense>0&&!girl||girl&&dash>0)return;
  int period=AttackPeriod(foe);
  foe.t++;
  if(foe.t==period-36||foe.aim==0&&foe.t>period-36){foe.aim=x;foe.heading=x>=foe.x?1:-1;}
  if(foe.t<period-36&&foe.hit<=0){
   if(Math.Abs(x-foe.x)>83){
    float speed=foe.boss?2.2f:1.55f;
    foe.heading=x>=foe.x?1:-1;
    float patrol=foe.boss?510:65;
    foe.x=Math.Max(foe.home-patrol,Math.Min(foe.home+patrol,foe.x+foe.heading*speed));
   }
  }
  if(foe.t>=period){
   int pattern=EnemyPattern(foe);
   if(pattern==0)waves.Add(new Wave{x=foe.x+foe.heading*28,y=foe.y-10,v=foe.heading*7,w=foe.boss?35:23,kind=0});
   if(pattern==1){
    float speed=foe.heading*(foe.boss?6.5f:5);
    waves.Add(new Wave{x=foe.x,y=foe.y-50,v=speed,w=16,kind=1});
    if(foe.boss&&(foe.life*2<=foe.max||diff==2))waves.Add(new Wave{x=foe.x,y=foe.y-121,v=speed*.87f,w=13,kind=1});
   }
   if(pattern==2)waves.Add(new Wave{x=foe.aim,y=280,w=foe.boss?48:32,kind=2});
   foe.t=0;foe.move++;
  }
  if(Math.Abs(foe.x-x)<(foe.boss?36:26)&&Math.Abs(y-foe.y)<57&&foe.hit<=0)Hurt(12);
 }
 Graphics g;
 Color ink=Color.FromArgb(222,12,21,37),ice=Color.FromArgb(166,242,244),gold=Color.Wheat,red=Color.LightCoral;
 void Box(float a,float b,float w,float h,Color c){using(var brush=new SolidBrush(c))g.FillRectangle(brush,a,b,w,h);}
 void TextAt(string s,float a,float b,int size=15,Color c=default(Color)){
 using(var f=new Font("Microsoft YaHei",size,GraphicsUnit.Pixel))
 using(var brush=new SolidBrush(c.IsEmpty?Color.White:c)){
 float u=a-g.MeasureString(s,f).Width/2;g.DrawString(s,f,Brushes.Black,u+1,b+1);g.DrawString(s,f,brush,u,b);}
 }
 void Ring(float a,float b,float rad,Color c,float width=2){
 using(var p=new Pen(c,width))g.DrawEllipse(p,a-rad,b-rad,rad*2,rad*2);}
 void Gem(float a,float b,Color c){
 b+=4*(float)Math.Sin(clock*.06);Ring(a,b,16,c);TextAt("◆",a,b-15,22,c);}
 void Sprite(int i,float a,float b,float h,int facing=1,float angle=0){
 var st=g.Save();g.TranslateTransform(a,b);g.RotateTransform(angle);
 g.ScaleTransform(i==1?-facing:facing,1);
 float w=h*art[i].Width/art[i].Height;g.DrawImage(art[i],-w/2,-h,w,h);g.Restore(st);}
 static float Clamp01(float v){return Math.Max(0,Math.Min(1,v));}
 static float Ease(float v){v=Clamp01(v);return v*v*(3-2*v);}
 static float Sine(float v){return (float)Math.Sin(v);}
 HeroPose CurrentPose(){
  float speed=Clamp01(Math.Abs(vx)/5.4f), breath=Sine(clock*.055f);
  if(stun>0)return new HeroPose(-18,5,-9,.35f,-8,-7,15);
  if(dash>0)return new HeroPose(17+roll*2,9,-12+roll*.65f,.73f,14,-3,-28);
  if(dive>0)return new HeroPose(13,-1,3,.38f,16,-27,24);
  if(attack>0){
   float progress=Clamp01(1-attack/(float)attackLength);
   float swing=Sine(progress*3.14159f);
   return new HeroPose(8+swing*(attackWeapon==3?19:10),2-swing*2,3,.18f,13+swing*24,attackWeapon==2?13:combo==0?12-swing*30:combo==1?swing*32-9:22-swing*42,-7-swing*9);
  }
  if(pose>0)return new HeroPose(9,4,0,.16f,12+Sine(pose*.12f)*9,4,-4);
  if(landing>0){float weight=landing/9f;return new HeroPose(15*weight,10*weight,3,weight*.48f,3,-11*weight,-9*weight);}
  if(airTurn>0){float rise=airTurn/18f;return new HeroPose(-8*rise,-2,4,.8f*rise,-12*rise,23*rise,14);}
  if(takeoff>0){float spring=takeoff/7f;return new HeroPose(-9+spring*14,4*spring,10,.24f+spring*.25f,-5,14-17*spring,-14);}
  if(!ground){
   float fall=Clamp01((vy+5)/14);
   return new HeroPose(2+7*fall,0,6,.54f*(1-fall)+.08f,-6-4*fall,12-3*fall,13*fall-8);
  }
  if(skid>0)return new HeroPose(-14,5,11*skid/7f,.28f,6,9,17);
  if(focus>0&&sense>0&&speed<.16f)return new HeroPose(3,1,0,.08f,14,17,-3);
  float step=Sine(runCycle)*speed;
  return new HeroPose(speed*11,Math.Abs(step)*-3+breath*(1-speed),step*18,0,-step*.54f,-step*.26f,-speed*13+breath*2);
 }
 void Stroke(Pen pen,float x0,float y0,float x1,float y1,float x2,float y2){
  g.DrawLines(pen,new[]{new PointF(x0,y0),new PointF(x1,y1),new PointF(x2,y2)});
 }
 void DrawHeroRig(int character,float px,float py,float scale,int facing,HeroPose form,float walkPhase=-1,float walkWeight=1){
  bool traveler=character==1;
  Color coat=traveler?Color.FromArgb(98,89,109):Color.FromArgb(55,79,99);
  Color edge=traveler?Color.FromArgb(146,133,155):Color.FromArgb(113,147,163);
  Color boots=traveler?Color.FromArgb(54,50,64):Color.FromArgb(33,49,64);
  var stage=g.Save();
  g.TranslateTransform(px,py);g.ScaleTransform(facing*scale,scale);
  for(int layer=0;layer<2;layer++){
   float stride=form.Stride*(layer==0?-1:1)*(traveler?.60f:.8f);
   float tuck=form.Tuck*(layer==0?1:.68f);
   float hip=-32+form.Hips;
   float toe=stride+(layer==0?-4:4);
   float sole=-Math.Max(0,Math.Abs(stride)-7)*.33f-tuck*25;
   float knee=toe*.52f+tuck*13;
   if(walkPhase>=0){
    float phase=(walkPhase+layer*.5f)%1;
    const float stance=.59f, span=23f;
    float swing=Clamp01((phase-stance)/(1-stance));
    toe+=(phase<stance?span/2-phase*span/stance:-span/2+span*Ease(swing))*walkWeight;
    sole=-Sine(swing*3.14159f)*6*walkWeight;
    knee=(toe*.48f-sole*.64f);
   }
   using(var leg=new Pen(layer==0?Color.FromArgb(38,43,55):boots,layer==0?8:10)){
    leg.StartCap=leg.EndCap=LineCap.Round;leg.LineJoin=LineJoin.Round;
    Stroke(leg,layer==0?-6:4,hip,knee,(sole+hip)*.49f,toe,sole-3);
   }
   using(var solePen=new Pen(layer==0?Color.FromArgb(30,33,43):boots,layer==0?4:6)){
    solePen.EndCap=LineCap.Round;g.DrawLine(solePen,toe-3,sole-2,toe+6,sole-2);
   }
  }
  // Preserve the painted hood, sleeves and hem; only the moving boots emerge underneath.
  float motion=walkPhase>=0?walkWeight:Clamp01(Math.Abs(form.Stride)/14+form.Tuck);
  float lift=traveler?1+motion*4:3+motion*6;
  float h=99-lift-form.Hips;
  float lean=Math.Max(-10,Math.Min(13,form.Lean*.58f));
  if(character==hero && (mode=="scene"||mode=="play") && Resonant()){
   DrawAspect(0,-lift,h,character,walkPhase>=0);
  }
  Sprite(character,0,-lift,h,1,lean);
  if(walkPhase>=0||attack>0||pose>0||sense>0||Math.Abs(vx)>1){
   var arm=g.Save();
   g.TranslateTransform(0,-33+form.Hips);g.RotateTransform(form.Lean);
   float wrist=9+form.Reach,wy=-7-form.Lift;
   using(var sleeve=new Pen(coat,5)){
    sleeve.LineJoin=LineJoin.Round;sleeve.StartCap=sleeve.EndCap=LineCap.Round;
    Stroke(sleeve,5,-26,7+form.Reach*.42f,-15-form.Lift*.27f,wrist,wy);
   }
   using(var palm=new SolidBrush(Color.FromArgb(184,170,157)))g.FillEllipse(palm,wrist-2,wy-2,5,4);
   g.Restore(arm);
  }
  g.Restore(stage);
 }
 bool Resonant(){
  if(mode=="scene")return sceneKind==3||sceneKind==1&&z==3;
  return Has("trace")&&(sense>0||aspectTime>0);
 }
 void DrawAspect(float cx,float foot,float h,int id,bool cinematic){
  Color color=id==0?Color.FromArgb(162,213,234):Color.FromArgb(214,190,232);
  float time=clock*.021f;
  float center=foot-h*.57f;
  IntroMist(cx,center,93,128,Color.FromArgb(115,color));
  using(var line=new Pen(Color.FromArgb(178,color),.85f)){
   if(id==0){
    var transform=g.Save();g.TranslateTransform(cx,center);g.RotateTransform(clock*.32f);
    g.DrawArc(line,-37,-37,74,74,32,275);
    for(int i=0;i<12;i++){g.RotateTransform(30);g.DrawLine(line,0,-35,0,-40);}
    g.DrawPolygon(line,new[]{new PointF(0,-45),new PointF(26,1),new PointF(0,44),new PointF(-26,1)});
    g.Restore(transform);
   }else{
    for(int j=0;j<6;j++){
     float wave=Sine(time+j*.75f);
     g.DrawBezier(line,cx-7,center-20+j*4,cx-40,center+wave*21,cx-19,foot-8,cx-42-j*4,foot-9+wave*8);
    }
   }
  }
 }
 void DrawStoryWalk(float start,float distance,float floor,float height,float travel,int character){
  float scale=height/88f;
  float moved=distance*travel;
  float phase=moved/(39*scale);
  float weight=Ease(travel*12)*(1-Ease((travel-.86f)/.14f));
  float stride=Sine(phase*6.28318f)*weight;
  float rise=(float)Math.Abs(Sine(phase*6.28318f))*weight;
  float cx=start+moved;
  IntroMist(cx,floor+3,height*.95f,16,Color.FromArgb(156,10,13,24));
  DrawHeroRig(character,cx,floor,scale,1,
   new HeroPose(2.5f*weight,-1.35f*rise,0,0,-3.2f*stride,-1.8f*stride,-4*weight+1.4f*stride),
   phase,weight);
 }
 void Actor(){
 if(ifr>0&&flash>0&&stun<=0&&clock%9<2)return;
 var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(dir,1);
 if(ground){
 using(var shadow=new SolidBrush(Color.FromArgb(110,8,11,20)))g.FillEllipse(shadow,-21,-4,42,8);
 if(landing>0)for(int i=0;i<6;i++){
 float spread=(9-landing)*1.8f+5;
 Box((i-2.5f)*spread,-3-(i%2)*spread*.4f,3,2,Color.FromArgb(landing*18,ice));}
 }
 if(airTurn>0||bounce>0){
 int ringTime=Math.Max(airTurn,bounce);
 float rad=14+(18-ringTime)*1.8f;
 using(var p=new Pen(Color.FromArgb(ringTime*12,bounce>0?gold:girl?Color.Plum:ice),2))
  g.DrawEllipse(p,-rad,-3-rad*.22f,rad*2,rad*.44f);
 }
 if(dash>0)for(int i=0;i<6;i++)Box(-106+i*12,-14-i*7,89-i*8,2,Color.FromArgb(155,ice));
 if(skid>0)for(int i=0;i<4;i++)Box(7+i*6,-2-i%2*4,4,2,Color.FromArgb(skid*21,gold));
 DrawHeroRig(hero,0,0,1,1,CurrentPose());
 if(attack>0&&dive<=0)DrawHeldWeapon(CurrentPose());
 if(dive>0){
  using(var p=new Pen(gold,3))g.DrawArc(p,-27,-49,54,55,18,144);
  for(int i=0;i<4;i++)Box(-16+i*11,-44-i*5,2,33-i*5,Color.FromArgb(180,gold));
 }else if(attack>0||pose>0){
 float a=attack>0?(combo==1?-1:1)*(attack/(combo==2?24f:16f)*125-63):28;
 if(attack>0)Ring(32,-49+a*.18f,6+Math.Max(0,attack)*.24f,Color.FromArgb(128,ice));
 if(attack>0&&(attackWeapon<=1||attackWeapon==3||attackWeapon==4||attackWeapon==5)&&(attackWeapon!=3||attack<=attackLength-10)){float q=attackWeapon==1?178:attackWeapon==3?116:attackWeapon==4?85:attackWeapon==5?146:combo==2?138:105;
 for(int i=0;i<5;i++)using(var p=new Pen(Color.FromArgb(230-i*40,girl?Color.Plum:ice),3))g.DrawArc(p,-q,-49-q*.55f,q*2,q*1.1f,-60+a*.7f,120+i*7);}
 }
 g.Restore(st);}
 void DrawHeldWeapon(HeroPose form){
  var hand=g.Save();g.TranslateTransform(0,-33+form.Hips);g.RotateTransform(form.Lean);
  g.TranslateTransform(9+form.Reach,-7-form.Lift);
  float t=1-attack/(float)attackLength;
  g.RotateTransform(attackWeapon==2?-42:attackWeapon==3?-78+145*Ease(t*1.7f):-40+82*Ease(t));
  DrawWeaponGlyph(attackWeapon);
  g.Restore(hand);
 }
 void DrawWeaponGlyph(int id){
  int length=id==1?51:id==2?39:id==5?46:28;
  float tip=-length;
  Color bone=Color.FromArgb(201,191,158);
  Color patina=Color.FromArgb(119,169,149);
  using(var handle=new Pen(Color.FromArgb(101,84,78),4))g.DrawLine(handle,0,10,0,-length);
  if(id==0||id==4){
   using(var edge=new SolidBrush(bone))g.FillPolygon(edge,new[]{new PointF(-4,-5),new PointF(3,tip-15),new PointF(id==0?8:3,tip+13),new PointF(3,-5)});
  }else if(id==1){
   using(var edge=new Pen(bone,4))g.DrawBezier(edge,-3,tip+12,-16,tip-29,27,tip-9,22,tip+5);
   for(int i=0;i<4;i++)Box(2+i*4,tip-9+i,2,7,patina);
  }else if(id==2||id==6){
   Eye(0,tip,id==6?26:15,id==6?12:8,patina);Ring(0,tip,id==6?16:10,bone);
   if(id==6){Ring(0,tip,21,patina);Eye(0,tip-13,8,4,bone);}
  }else if(id==5){
   using(var whip=new Pen(patina,4))g.DrawBezier(whip,0,-4,-31,tip+2,32,tip-41,16,tip-11);
   for(int i=0;i<4;i++)Ring(-12+i*6,tip-8-i*4,2,bone,1);
  }else{
   using(var head=new SolidBrush(id==3?Color.FromArgb(78,89,91):Color.FromArgb(102,116,91)))
    g.FillPolygon(head,new[]{new PointF(-14,tip-5),new PointF(-7,tip-17),new PointF(8,tip-16),new PointF(15,tip-5),new PointF(11,tip+6),new PointF(-12,tip+7)});
   Eye(0,tip-5,13,6,id==3?bone:patina);
  }
 }
 void Backdrop(){
 const int blendWidth=420;
 float center=cam+480;
 int zone=Math.Min(4,(int)(center/(4*W)));
 int left=Math.Max(0,Math.Min(3,(int)((center+blendWidth)/(4*W))-1));
 float blend=(center-(left+1)*4*W+blendWidth)/(2*blendWidth);
 if(blend<=0||blend>=1){PaintLandscape(zone);return;}
 float edge=1060-1160*blend;
 var saved=g.Save();
 g.SetClip(new RectangleF(0,0,Math.Max(0,edge+1),540),CombineMode.Intersect);
 PaintLandscape(left);
 g.Restore(saved);
 saved=g.Save();
 g.SetClip(new RectangleF(edge,0,1160,540),CombineMode.Intersect);
 PaintLandscape(left+1);
 g.Restore(saved);
 using(var fog=new LinearGradientBrush(new RectangleF(edge-100,0,200,540),Color.Transparent,Color.Transparent,0f)){
  var shades=new ColorBlend(3);
  shades.Positions=new float[]{0,.5f,1};
  shades.Colors=new[]{Color.FromArgb(0,34,40,58),Color.FromArgb(255,34,40,58),Color.FromArgb(0,34,40,58)};
  fog.InterpolationColors=shades;
  g.FillRectangle(fog,edge-100,0,200,540);
 }
 }
 void Eye(float a,float b,float w,float h,Color color){
  using(var bright=new SolidBrush(color)){
   g.FillEllipse(Brushes.Black,a-w*.64f,b-h*.68f,w*1.28f,h*1.36f);
   g.FillEllipse(bright,a-w/2,b-h/2,w,h);
   g.FillEllipse(Brushes.Black,a-w*.095f,b-h*.43f,w*.19f,h*.86f);
  }
 }
 void UpdatePitEnemy(Enemy f){
  f.hit--;
  if(Math.Abs(x-f.x)>530||Math.Abs(y-f.y)>245||!girl&&sense>0)return;
  f.t=(f.t+1)%150;
  if(f.t==80){f.aim=x;f.heading=x>f.x?1:-1;}
  if(f.kind==3){
   f.y=depth-81-17*Sine(f.t*.043f);
   if(f.t>=100&&f.t<=126){f.x+=f.heading*8;f.y+=68*Sine((f.t-100)*.12f);}
   else f.x+=(f.home-f.x)*.045f;
  }else if(f.kind==4){
   if(f.t>=115&&f.t<129&&Math.Abs(x-f.aim)<38&&y>depth-200)Hurt(13);
  }else{
   if(f.t==110)f.x=Math.Max(1220,Math.Min(1740,f.aim));
   f.y=depth-(f.t>110?105*Sine((f.t-110)*.078f):0);
  }
  if(f.hit<=0&&Math.Abs(x-f.x)<34&&Math.Abs(y-f.y)<64)Hurt(11);
 }
 void DrawEnemy(Enemy foe,int zone){
  if(underground!=(!foe.boss&&foe.kind>=3))return;
  if(underground){
   float cx=foe.x,cy=foe.y-30;
   Color glowColor=foe.kind==3?ice:foe.kind==4?Color.Plum:gold;
   using(var arm=new Pen(Color.FromArgb(21,28,38),6)){
    for(int j=-3;j<=3;j++){
     float sway=12*Sine(tick*.08f+j);
     if(foe.kind==3)g.DrawBezier(arm,cx,cy,cx+j*9,cy-31,cx+j*17,cy+sway,cx+j*21,cy-23+sway);
     else if(foe.kind==4)g.DrawBezier(arm,cx,cy,cx+j*17,cy-30,cx+j*8,cy-46,cx+j*14,cy-62+sway);
     else g.DrawBezier(arm,cx,cy,cx+j*12,cy-18,cx+j*16,cy+9,cx+j*17,cy+32);
    }
   }
   g.FillEllipse(Brushes.Black,cx-25,cy-23,50,49);Eye(cx,cy-6,27,12,glowColor);
   if(foe.t>=80&&foe.t<129){
    Ring(cx,cy,33,red);
    if(foe.kind==4)Box(foe.aim-38,depth-200,76,200,Color.FromArgb(foe.t<115?67:192,red));
    if(foe.kind==5)Ring(Math.Max(1220,Math.Min(1740,foe.aim)),depth-15,26,red);
   }
   Box(cx-24,cy-36,48f*foe.life/foe.max,3,glowColor);
   return;
  }
  if(foe.mimic&&foe.reveal==0&&sense<=0){
   var stone=g.Save();g.TranslateTransform(foe.x,foe.y);
   using(var rock=new SolidBrush(Color.FromArgb(43,48,61)))
    g.FillPolygon(rock,new[]{new Point(-31,0),new Point(-23,-38),new Point(-14,-69),new Point(12,-70),new Point(26,-34),new Point(33,0)});
   using(var seam=new Pen(Color.FromArgb(108,116,139),2))g.DrawLines(seam,new[]{new Point(-18,-54),new Point(2,-45),new Point(-4,-33),new Point(16,-27)});
   if(clock%155<6)Eye(2,-42,12,4,Color.Plum);
   g.Restore(stone);return;
  }
  int period=AttackPeriod(foe);
  float charge=Math.Max(0,Math.Min(1,(foe.t-period+36)/36f));
  int pattern=zone==z?EnemyPattern(foe):foe.kind%3;
  if(charge>0&&pattern==2){
   int width=foe.boss?96:64;
   Box(foe.aim-width/2,221,width,239,Color.FromArgb((int)(34+charge*76),red));
   Box(foe.aim-width/2,455,width,4,red);
  }
  float hurt=foe.hit>0?foe.hit/11f:0;
  float bob=(float)Math.Sin(tick*.068+foe.home*.13);
  int type=foe.kind%3;
  Color light=charge>0?Color.FromArgb(249,147,115):glow[type];
  Color shell=foe.hit>6?Color.FromArgb(208,223,225):foe.mimic?Color.FromArgb(62,47,78):flesh[type];
  var drawing=g.Save();
  g.TranslateTransform(foe.x-hurt*foe.heading*7,foe.y);
  g.ScaleTransform(foe.heading*(foe.boss?1.58f:1),foe.boss?1.55f:1);
  float coreY=(type==1?-53:-33)+bob*(type==1?5:2);
  using(var dark=new SolidBrush(Color.FromArgb(125,10,12,25)))g.FillEllipse(dark,-40,-5,80,10);
  int limbs=foe.boss?8:5;
  for(int i=0;i<limbs;i++){
   float spread=(i/(limbs-1f)-.5f)*2;
   float sway=(float)Math.Sin(tick*.089+i*1.38)*7;
   float tipX=spread*(type==0?45:36)+sway+charge*12;
   float tipY=type==1?-11+Math.Abs(spread)*-22:-3;
   using(var limb=new GraphicsPath()){
    limb.AddBezier(spread*13,coreY+5,spread*55,coreY+12,tipX*.56f,tipY-9,tipX,tipY);
    limb.AddBezier(tipX,tipY,tipX*.45f,tipY-1,spread*24,coreY+33,spread*9,coreY+12);
    limb.CloseFigure();
    using(var brush=new SolidBrush(shell))g.FillPath(brush,limb);
    using(var edge=new Pen(Color.FromArgb(190,18,22,28),1.5f))g.DrawPath(edge,limb);
   }
  }
  if(foe.boss&&zone!=0&&zone!=3){
   Sprite(zone==1?6:zone==2?7:8,0,-4,94,1,bob*2);
  }else{
   using(var core=new GraphicsPath()){
    core.AddBezier(-34,coreY+11,-42,coreY-31,-4,coreY-25,17,coreY-18);
    core.AddBezier(17,coreY-18,42,coreY-30,47,coreY+13,19,coreY+16);
    core.AddBezier(19,coreY+16,-15,coreY+27,-36,coreY+18,-34,coreY+11);
    core.CloseFigure();
    using(var brush=new LinearGradientBrush(new RectangleF(-44,coreY-35,90,67),shell,Color.FromArgb(15,22,30),90))g.FillPath(brush,core);
   }
  }
  Eye(13,coreY-5,20+charge*6,10+charge*4,foe.mimic?Color.Plum:light);
  Eye(-11,coreY+2,9,5,light);
  Eye(28,coreY+6,8,5,light);
  if(type==1||foe.boss){Eye(1,coreY-19,8,6,light);Eye(-22,coreY-8,6,4,light);}
  if(charge>0){
   using(var pen=new Pen(Color.FromArgb((int)(100+charge*155),light),2))
    g.DrawArc(pen,-38,coreY-39,76,70,-158,75+charge*220);
  }
  g.Restore(drawing);
  float barY=foe.y-(foe.boss?165:95);
  Box(foe.x-28,barY,56,3,Color.FromArgb(155,12,19,30));
  Box(foe.x-28,barY,56f*foe.life/foe.max,3,foe.hit>0?ice:red);
 }
 void DrawWave(Wave wave){
  if(wave.kind==4){Eye(wave.x,wave.y,28,12,ice);Ring(wave.x,wave.y,13,ice);}
  else if(wave.kind==5){Eye(wave.x,wave.y,21,6,Color.Plum);}
  else if(wave.kind==6){using(var ring=new Pen(gold,2))g.DrawArc(ring,wave.x-30,wave.y-15,60,28,183,174);}
  else if(wave.kind==3){
   using(var pen=new Pen(ice,3))g.DrawArc(pen,wave.x-25,wave.y-24,50,48,wave.v>0?-85:95,170);
   Box(wave.x-(wave.v>0?39:0),wave.y-1,37,2,Color.FromArgb(117,ice));
  }else if(wave.kind==2){
   using(var beam=new LinearGradientBrush(new RectangleF(wave.x-wave.w,175,wave.w*2,286),Color.FromArgb(25,red),Color.FromArgb(225,red),90f))
    g.FillRectangle(beam,wave.x-wave.w,175,wave.w*2,286);
  }else if(wave.kind==1){
   Eye(wave.x,wave.y,24,14,Color.LightSalmon);Ring(wave.x,wave.y,16,red);
  }else{
   using(var pen=new Pen(Color.FromArgb(210,red),4))g.DrawArc(pen,wave.x-wave.w,wave.y-22,wave.w*2,37,190,140);
  }
 }
 void DrawWatcher(){
  float opacity=opening==3?Math.Max(0,1-openingFrame/62f):opening==1?openingFrame/47f:1;
  if(opening==0||opening>=4||opacity<=0)return;
  float px=opening==3?385+openingFrame*4.3f:385;
  float py=opening==3?201-openingFrame*1.9f:201;
  var lurker=g.Save();g.TranslateTransform(px,py);
  using(var fog=new GraphicsPath()){
   fog.AddEllipse(-189,-107,378,220);
   using(var shade=new PathGradientBrush(fog)){
    shade.CenterColor=Color.FromArgb((int)(238*opacity),5,8,18);
    shade.SurroundColors=new[]{Color.Transparent};g.FillPath(shade,fog);
   }
  }
  using(var tendril=new Pen(Color.FromArgb((int)(175*opacity),8,11,24),13)){
   tendril.EndCap=LineCap.Round;
   for(int i=-2;i<=2;i++){
    float sway=13*(float)Math.Sin(clock*.035+i*2);
    g.DrawBezier(tendril,24+i*10,-14,103+i*15,-87+i*9,-70+i*47,29+sway,-112+i*24,97+sway);
   }
  }
  if(opening>=2)Eye(0,0,69*opacity,19*opacity,Color.FromArgb((int)(255*opacity),190,209,242));
  g.Restore(lurker);
 }
 void DrawExtras(int section){
  if(section==0){
   DrawWatcher();
   if(!Has("tuned")){Gem(856,197,Color.Plum);Ring(856,192,24,Color.FromArgb(105,ice));}
   if(Has("sawWatcher")||opening>=3){
    for(int i=0;i<6;i++)Box(420+i*28,450-(i%2)*3,14,3,Color.FromArgb(125-i*13,ice));
   }
  }
  foreach(int px in BellPads(section)){
   int y0=PadY(section,px);
   Ring(px,y0-8,17,gold,3);Box(px-25,y0-3,50,3,gold);
  }
  if(section!=r)return;
  Trial trial=CurrentTrial;
  if(section!=0&&trial.Section==section&&!Has("trial"+section)){
   Gem(trial.X,trial.Y-38,Color.Plum);
   if(TrialActive&&(section!=9||sense>0)){
    int tx=trial.Nodes[trialStep*2],ty=trial.Nodes[trialStep*2+1];
    Gem(tx,ty-32,section==13?red:ice);Ring(tx,ty-26,29,section==13?red:ice);
   }
  }
  foreach(var particle in sparks)
   Box(particle.X,particle.Y,2+particle.Life/12,2,Color.FromArgb(Math.Min(255,particle.Life*12),particle.Tint));
 }
 void DrawGearAndBridges(int section){
  int item=Array.IndexOf(weaponSections,section);
  if(item>0&&!OwnWeapon(item)){
   float py=weaponY[item]-14+2*Sine(clock*.07f);
   var glyph=g.Save();g.TranslateTransform(weaponX[item],py);g.ScaleTransform(.71f,.71f);
   DrawWeaponGlyph(item);g.Restore(glyph);
   using(var rim=new Pen(Color.FromArgb(133,gold),1))g.DrawEllipse(rim,weaponX[item]-21,py+5,42,6);
  }
  int bridge=Array.IndexOf(returnRoutes,section);
  if(bridge>=0){
   Gem(returnSwitches[bridge],420,Has("bridge"+section)?ice:gold);
   if(!Has("bridge"+section)){
    for(int px=440;px<1590;px+=57)Box(px,458,18,1,Color.FromArgb(115,gold));
   }
  }
 }
 void DrawSection(int section){
 if(underground&&section!=r)return;
 int zone=section/4,segment=section%4;
 var contents=sections[section];
 bool unlocked=Has("s"+section);
 bool shown=sense>0||unlocked;
 if(section==heights[zone]){
  int peak=Summit(zone);
  for(int i=1;i<=8;i++){
   int px=climbs[zone][i],py=ClimbHeight(zone,i);
   if(py<cameraY-120||py>cameraY+650)continue;
   using(var chainPen=new Pen(Color.FromArgb(110,24,29,43),2))
    for(int side=-1;side<=1;side+=2)g.DrawLine(chainPen,px+side*61,py,px+side*61,py-230);
  }
  Gem(peak,summitY-57,Has("high"+zone)?ice:gold);
  TextAt(shrines[zone],peak,summitY-122,17,gold);
 }
 foreach(var t in contents.Tiles){
  if(underground!=(t.k>=5))continue;
  if(t.x+t.w+section*W<cam||t.x+section*W>cam+960)continue;
  if(t.k==3&&!Has("bridge"+section))continue;
  int b=TileHeight(t);
  if(b<cameraY-140||b>cameraY+550)continue;
  if(t.k==2&&!shown){for(int i=0;i<t.w;i+=12)Box(t.x+i,b,5,1,Color.FromArgb(90,ice));continue;}
  int h=t.y==460||t.k==6?110:21;
  Color stone=new[]{Color.FromArgb(55,69,89),Color.FromArgb(43,59,62),Color.FromArgb(69,61,88),Color.FromArgb(55,51,74),Color.FromArgb(66,69,84)}[zone];
  using(var br=new LinearGradientBrush(new Rectangle(t.x,b,t.w,h),stone,Color.FromArgb(13,19,36),90f))g.FillRectangle(br,t.x,b,t.w,h);
  Box(t.x,b,t.w,3,t.k==2?ice:t.k==1||t.k==3?gold:t.k==4?Color.FromArgb(177,186,172):Color.LightSteelBlue);
  int first=Math.Max(8,(int)(cam-section*W-t.x-10)/27*27+8);
  for(int i=first;i<t.w-12&&t.x+i+section*W<cam+967;i+=27){
   int j=(i*37+t.x)%14;Box(t.x+i,b+5,2,j,ink);Box(t.x+i+3,b+5,13,1,Color.SlateGray);
  }
 }
 if(underground){
  for(int i=0;i<2;i++)Box(1720+i*62,460,2,depth-460,Color.SlateGray);
  Gem(1750,depth-50,ice);
  if(!Has("well"+r))Gem(1120,depth-162,gold);
  foreach(var enemy in foes)DrawEnemy(enemy,zone);
  foreach(var wave in waves)DrawWave(wave);
  return;
 }
 if(section==r&&hasPit){
  using(var arch=new Pen(Color.FromArgb(31,37,49),10))g.DrawArc(arch,mouth-44,383,88,150,180,180);
  Gem(mouth,420,gold);
 }
 if(segment!=3&&section>0&&(tick+17*section)%150>(girl?58:78))Box(962,220,76,320,Color.FromArgb((tick+17*section)%150>=116?154:39,red));
 if(section==r&&npc)Sprite(new[]{0,2,3,4,5}[zone],302,460,113);
 if(section==18&&!Has("n4"))Sprite(5,335,460,114);
 Gem(100,411,ice);Ring(100,411,32,ice);
 if(pages.Contains(section)&&!Has("p"+section))Gem(1150,120,gold);
 if(section==r&&treasure)Gem(rx,ry-65,Color.Plum);
 if(segment==2)Gem(1525,225,unlocked?ice:gold);
 if(Blocked(section)){
  for(int i=0;i<5;i++)Box(W-17+i*4,0,3,460,Color.FromArgb(135-i*19,red));
  TextAt(segment==3?"安抚残响":"解除上层封印",W-76,316,14,red);
 }
 foreach(var f in contents.Enemies)
  if(f.x+section*W>cam-190&&f.x+section*W<cam+1150)DrawEnemy(f,zone);
 foreach(var wave in contents.Waves)DrawWave(wave);
 DrawExtras(section);DrawGearAndBridges(section);
 }
 void IntroMist(float cx,float cy,float width,float height,Color tint){
  using(var shape=new GraphicsPath()){
   shape.AddEllipse(cx-width/2,cy-height/2,width,height);
   using(var light=new PathGradientBrush(shape)){
    light.CenterColor=tint;light.SurroundColors=new[]{Color.Transparent};g.FillPath(light,shape);
   }
  }
 }
 void DrawFissure(float x0,float y0,float opening,Color light){
  float spread=9+58*opening;
  using(var torn=new GraphicsPath()){
   torn.AddBezier(x0,y0,x0+spread,y0+108,x0-spread*.2f,y0+206,x0+11,y0+328);
   torn.AddBezier(x0+11,y0+328,x0-spread,y0+225,x0+spread*.14f,y0+118,x0,y0);
   torn.CloseFigure();
   g.FillPath(Brushes.Black,torn);
   using(var seam=new Pen(Color.FromArgb(124,light),1.4f))g.DrawPath(seam,torn);
  }
  float blink=Ease((opening-.51f)*4.5f)*(1-Ease((opening-.84f)*6));
  if(blink>.04f)Eye(x0+8,y0+155,21+9*blink,4+6*blink,light);
 }
 void DrawIntro(){
  int beat=introFrame<218?0:introFrame<436?1:2;
  int start=beat*218;
  float t=Clamp01((introFrame-start)/218f);
  Color light=girl?Color.FromArgb(211,181,239):Color.FromArgb(172,226,232);
  int scene=girl||beat==2?0:beat==0?2:4;
  int drift=(int)(32*Ease(t));
  g.DrawImage(bg[scene],-drift,-18,1010,570);
  DrawStorm(.23f);
  Box(0,0,960,540,Color.FromArgb(beat==1?126:89,8,14,29));
  IntroMist(530,369,1060,245,Color.FromArgb(106,11,19,35));
  for(int i=0;i<29;i++){
   float px=(i*179+introFrame*(.26f+i%4*.18f))%1010-25;
   float py=106+(i*59)%314+Sine(introFrame*.029f+i*1.3f)*13;
   Box(px,py,2+i%3,1+i%2,Color.FromArgb(60+i%5*16,light));
  }
  if(beat==0&&girl){
   float rise=Ease((t-.21f)*1.8f);
   IntroMist(355,385,495,72,Color.FromArgb(165,16,21,35));
   Sprite(hero,345,384,136,1,6*(1-rise));
   for(int i=0;i<5;i++){
    float travel=Ease(t*1.8f-i*.19f);
    if(travel<=0)continue;
    using(var brush=new SolidBrush(Color.FromArgb((int)(146*travel),light)))
     g.FillEllipse(brush,404+i*45,379-i*5,15,3);
   }
  }else if(beat==0){
   float reach=Ease((t-.16f)*1.6f);
   Sprite(hero,340,392,144,1,2*reach);
   float paperX=415+28*reach,paperY=314-81*reach+Sine(introFrame*.068f)*5;
   IntroMist(paperX,paperY,177,164,Color.FromArgb(120,light));
   var paper=g.Save();g.TranslateTransform(paperX,paperY);g.RotateTransform(-11+Sine(introFrame*.055f)*17);
   using(var paperTint=new SolidBrush(Color.FromArgb(159,146,126)))
    g.FillPolygon(paperTint,new[]{new Point(-22,-15),new Point(19,-17),new Point(22,11),new Point(13,8),new Point(-20,16)});
   using(var inkLine=new Pen(Color.FromArgb(161,55,51,58),1.3f))
    g.DrawBezier(inkLine,-15,7,-4,-26,8,22,17,-9);
   g.Restore(paper);
  }else if(beat==1){
   float open=Ease(t*1.45f);
   IntroMist(609,281,230+open*220,290+open*140,Color.FromArgb(146,light));
   if(!girl)DrawFissure(609,101,open,light);
   else for(int i=0;i<4;i++){
    float radius=(t*92+i*24)%96;
    using(var echo=new Pen(Color.FromArgb((int)(140*(1-radius/96)),light),1))
     g.DrawArc(echo,658-radius,299-radius,radius*2+1,radius*2+1,112,135);
   }
   float cx=304+252*Ease(t);
   IntroMist(cx,405,218,29,Color.FromArgb(163,8,11,25));
   DrawStoryWalk(304,252,397,122,Ease(t),hero);
   IntroMist(cx+100,376,310,61,Color.FromArgb(129,22,29,44));
   if(t>.86f)Box(0,0,960,540,Color.FromArgb((int)(235*Ease((t-.86f)/.14f)),12,18,32));
  }else{
   float offset=Ease((t-.05f)*1.85f);
   float cx=80+265*offset;
   IntroMist(114,268,348,425,Color.FromArgb((int)(155*(1-offset*.73f)),light));
   DrawStoryWalk(80,265,409,123,offset,hero);
   IntroMist(cx+113,370,342,65,Color.FromArgb(139,25,31,48));
   float signal=Ease((t-.54f)*2.7f);
   if(signal>0){IntroMist(687,221,168,125,Color.FromArgb((int)(89*signal),light));Eye(687,221,17*signal,5*signal,light);}
  }
  Box(0,0,960,51,Color.FromArgb(239,6,10,20));Box(0,445,960,95,Color.FromArgb(241,6,10,20));
  TextAt(girl?"伊琳   /   迷途旅人":"艾瑟   /   观测学者",480,15,18,gold);
  string[] captions=girl
   ?new[]{"伊琳在断拱下醒来。石灰落满肩头，她想不起自己怎么来的。","她试着走了一步。回廊深处，迟了一拍的脚步也响了。","我不记得来路，只知道这里有我缺失的东西。"}
   :new[]{"失踪导师的手稿，留下了最后一处坐标。","艾瑟对准坐标。观测室的墙上裂开一道光。","他跨过裂口，来到灰壳回廊。手稿还在发热。"};
  TextAt(captions[beat],480,465,19);
  TextAt("Enter / Esc  跳过",858,511,13,light);
  Box(0,538,960f*introFrame/IntroDuration,2,light);
  float fade=beat==0?1-Ease(introFrame/24f):beat==2?Math.Max(1-Ease((introFrame-436)/19f),Ease((introFrame-648)/26f)):0;
  if(fade>0)Box(0,0,960,540,Color.FromArgb((int)(255*fade),5,8,17));
 }
 void DrawStoryScene(){
  float t=Ease(sceneFrame/192f);
  float drift=22*t;
  g.DrawImage(bg[z],-drift,-15,991,568);
  DrawStorm(.19f);
  Box(0,0,960,540,Color.FromArgb(132,9,13,25));
  Color light=sceneKind==2?Color.LightSalmon:sceneKind==3?gold:ice;
  float subject=sceneKind==1?648+53*t:662-39*t;
  IntroMist(subject,292,379,322,Color.FromArgb(122,light));
  DrawStoryWalk(259,63,420,132,Ease((sceneFrame-10)/118f),hero);
  if(sceneArt>=0)Sprite(sceneArt,subject,415,sceneKind==2?249:162,-1,0);
  else if(sceneArt==-2){
   if(girl){
    var leaf=g.Save();g.TranslateTransform(740-307*t,183+122*t+14*Sine(t*11));g.RotateTransform(25*Sine(t*8));
    Box(-16,-21,32,42,Color.FromArgb(195,201,197,180));
    for(int i=0;i<5;i++)Box(-11,-14+i*6,17+i%3*2,1,ink);
    g.Restore(leaf);
   }else for(int i=0;i<6;i++){
    using(var dust=new SolidBrush(Color.FromArgb((int)(185*Ease(4*t-.42f*i)),light)))
     g.FillEllipse(dust,405+i*42,411-i%2*5,18,4);
   }
  }else DrawFissure(subject,133,t,light);
  if(sceneKind==0&&z==1&&girl&&sceneFrame>=104&&sceneFrame<122)Sprite(0,502,406,114,-1);
  IntroMist(subject+61-112*t,348,460,160,Color.FromArgb(192,14,19,33));
  if(sceneKind==3){
   for(int side=-1;side<=1;side+=2){
    float ray=600+side*136*t;
    using(var thread=new Pen(Color.FromArgb((int)(167*t),light),2))
     g.DrawBezier(thread,600,383,610,312,ray+side*27,251,ray,139+49*t);
   }
  }
  for(int i=0;i<27;i++){
   float px=(i*167+sceneFrame*(.31f+i%4*.24f))%968;
   float py=123+(i*67)%282-12*Sine(i+sceneFrame*.04f);
   Box(px,py,2+i%3,1+i%2,Color.FromArgb(68+i%4*20,light));
  }
  Box(0,0,960,55,ink);Box(0,440,960,100,ink);
  TextAt(sceneKind==2?names[z]:zones[z],480,16,19,light);
  TextAt(sceneLine,480,464,17);
  TextAt("Enter / Esc  跳过",859,510,13,light);
 }
 bool Charted(int section){
  return Has("map"+section)||section<=checkpoint||Has("p"+section);
 }
 void DrawMap(){
  Box(46,61,868,418,ink);
  TextAt("墟境地图",480,81,26,gold);
  for(int i=0;i<5;i++){
   if(i==mapZone)Box(78+i*162,132,155,35,Color.FromArgb(90,ice));
   TextAt(zones[i],155+i*162,138,18,i==mapZone?gold:ice);
  }
  for(int i=0;i<4;i++){
   int section=mapZone*4+i;
   int px=127+i*186;
   bool known=Charted(section);
   Box(px,237,153,51,known?Color.FromArgb(57,74,92):Color.FromArgb(35,42,55));
   if(i<3)Box(px+153,256,33,3,known?ice:Color.SlateGray);
   if(known){
    TextAt(new[]{"前庭","折径","封印阶","尽头"}[i],px+76,240,16,section==r?gold:ice);
    string marks=(section==r?"◆ ":"")+(section==checkpoint||Has("anchor"+section)?"锚 ":"")+
     (pages.Contains(section)?Has("p"+section)?"✦ ":"◇ ":"")+(Blocked(section)?"封":"");
    TextAt(marks,px+76,266,13,gold);
    if(Array.IndexOf(returnRoutes,section)>=0){
     Color path=Has("bridge"+section)?gold:Color.SlateGray;
     Box(px+12,302,130,2,path);Box(px+12,288,2,15,path);Box(px+140,288,2,15,path);
    }
   }else TextAt("?",px+76,249,17,Color.SlateGray);
  }
  TextAt("◆ 所在位置     锚 稳定锚点     ◇ 未取手稿     ✦ 已取手稿     封 封印",480,347,16);
  TextAt(Has("high"+mapZone)?shrines[mapZone]+"  ·  已共鸣":shrines[mapZone]+"  ·  云层之上",480,388,16,gold);
  TextAt("← → 浏览区域       M / Esc 返回",480,423,17,ice);
 }
 void DrawBag(){
  Box(61,52,838,436,ink);
  TextAt("道具背包",480,72,25,gold);
  TextAt("A   "+weaponNames[slotA]+"       B   "+weaponNames[slotB],480,119,19,ice);
  int first=Math.Max(0,Math.Min(bagCursor-2,weaponNames.Length-4));
  for(int i=first;i<first+4;i++){
   int py=164+(i-first)*41;
   if(i==bagCursor)Box(96,py-3,767,37,Color.FromArgb(80,ice));
   Color color=OwnWeapon(i)?Color.White:Color.SlateGray;
   TextAt((i==bagCursor?"◆  ":"")+weaponNames[i],207,py,18,color);
   TextAt(OwnWeapon(i)?weaponNotes[i]:"尚未发现",592,py,16,color);
  }
  string relics=string.Join("  /  ",relic.Where((item,i)=>Has("t"+i)));
  TextAt("手稿 "+count+"/7    遗物 "+(relics==""?"尚未发现":relics),480,340,15,gold);
  if(Has("tuned"))TextAt("残响  "+(Equipped("echoBlade")?"回锋":"浮羽")+"       3 回锋 / 4 浮羽",480,371,15,ice);
  TextAt("↑ ↓ 选择       1 装入 A       2 装入 B       B / Esc 返回",480,438,16,ice);
 }
 void Render(Graphics canvas){
 g=canvas;g.SmoothingMode=SmoothingMode.AntiAlias;
 g.InterpolationMode=InterpolationMode.Bilinear;
 if(mode=="intro"){DrawIntro();return;}
 if(mode=="scene"){DrawStoryScene();return;}
 bool menu=mode=="menu"||mode=="confirm";
 if(underground&&!menu)PaintLandscape(3);
 else{
  if(menu)PaintLandscape(4);else Backdrop();
  DrawStorm(.115f);
 }
 if(menu)Box(0,0,960,540,Color.FromArgb(105,5,14,32));
 if(menu){
 TextAt("墟 境 余 音",480,32,43,gold);TextAt("E C H O E S    O F    T H E    V O I D",480,101,12,ice);
 for(int i=0;i<2;i++){
 int a=355+i*250;
 Box(a-105,147,210,231,hero==i?ink:Color.FromArgb(111,17,26,44));
 if(hero==i)Box(a-105,147,210,2,gold);
 Sprite(i,a,310,145,i==0?1:-1);
 TextAt(i==0?"艾瑟   /   观测学者":"伊琳   /   迷途旅人",a,319,16,hero==i?gold:Color.White);
 TextAt(meta.Contains((i*3+2).ToString())?"✧  余音未尽":i==0?"凝视静止幻象":"虚影步穿越险境",a,347,13,ice);}
 TextAt("← → 选择旅人       ↑ ↓ 新旅程难度    "+levels[diff],480,402);
 TextAt(File.Exists(slot)?"Enter   继续旅程       N   重新开始":"Enter   踏入墟境",480,450,21,gold);
 TextAt("F11   全屏      ·      F8   音乐"+(muted?"关":"开")+"      ·      F9   试玩反馈      ·      Esc   退出",480,507,13);
 if(mode=="confirm"){Box(150,210,660,105,ink);TextAt("重新开始会覆盖当前角色进度，保留结局记录",480,229,18);TextAt("Enter  确认     /     其他键取消",480,267,16,gold);}return;}
 var world=g.Save();g.TranslateTransform(-cam,-cameraY);
 int firstSection=(int)cam/W;
 int lastSection=Math.Min(sections.Length-1,((int)cam+960)/W);
 for(int i=firstSection;i<=lastSection;i++){
  var part=g.Save();g.TranslateTransform(i*W,0);DrawSection(i);g.Restore(part);
 }
 g.TranslateTransform(r*W,0);Actor();g.Restore(world);
 if(flash>0)Box(0,0,960,540,Color.FromArgb(flash*7,red));
 Box(16,14,253,68,ink);
 TextAt("肉身  "+hp,65,23,14);TextAt("识值  "+mind,65,50,14);
 Box(111,30,hp*1.38f,6,gold);Box(111,57,mind*1.38f,6,ice);
 Box(700,14,247,68,ink);TextAt(zones[z]+"     手稿  "+count+"/7",824,23);
 TextAt(locked?room==3?names[z]:"寻找上层机关":page?"高处有手稿":"向右探索  ›",824,50,14,gold);
 if(notice>0)TextAt(msg,480,34,16,ice);
 TextAt((activeSlot==0?"A":"B")+"  "+weaponNames[weapon],145,84,15,gold);
 if(TrialActive){
  Box(303,50,354,31,ink);
  TextAt("铃声剩余  "+((trialTime+59)/60)+" 秒     "+trialStep+" / "+(CurrentTrial.Nodes.Length/2),480,56,15,ice);
 }
 if(r==0&&x>505&&x<820&&!Has("tuned")&&!TrialActive&&storyFrames<=0)
  TextAt("空中按 S + J 下斩，借铜铃弹上高处",480,91,15,gold);

 if(storyFrames>0&&mode=="play"){Box(170,86,620,36,ink);TextAt(story,480,95,15,gold);}
 string a0=ActionAt();if(a0!=""){Box(305,425,350,36,ink);TextAt("E     "+a0,480,431,16,gold);}
 Box(0,500,960,40,ink);TextAt("A D 移动    空格 二段跳    S+跳 下落    J 连击    S+J 下斩    K 闪避"+(cd>0?" …":" ✓")+"    L "+(girl?"聆听":"凝视")+(focus>0?" …":" ✓")+"    E 互动    Q 武器    M 地图    B 背包",480,510,13);
 if(mode=="talk"){Box(64,325,832,162,ink);Box(64,325,832,2,gold);
 TextAt(line,480,365,18);TextAt(choice==""?"E   继续":choice=="tune"?"1   回锋 · 三连击释放余刃        2   浮羽 · 下斩回弹刷新闪避":choice=="end"?(girl?"1   放下执念          2   执着溯源":"1   封存真相          2   强行阅览"):new[]{"","1   驻足          2   匆忙离开",girl?"1   安静伫立          2   追问身世":"1   倾听          2   强行翻阅","","1   看完仪式          2   触碰残影"}[z],480,430,16,gold);}
 if(mode=="map")DrawMap();
 if(mode=="bag")DrawBag();
 if(mode=="pause"){
 Box(65,75,830,393,ink);TextAt("观 测 手 记     /     "+levels[diff],480,103,21,gold);
 Box(120,214,723,2,Color.SlateGray);for(int i=0;i<5;i++){TextAt(zones[i],170+i*155,164);for(int j=0;j<4;j++){int n=i*4+j;TextAt(n==r?"◆":Has("p"+n)?"✦":pages.Contains(n)?"◇":"·",120+i*155+j*33,198,20,n==r?gold:ice);}}
 TextAt("◆ 所在位置     ◇ 未取手稿     ✦ 已取手稿",480,250);
 TextAt("肉身崩塌  "+deaths+"       认知失稳  "+lost+"       锚点  "+zones[checkpoint/4]+" "+(checkpoint%4+1),480,291);
 string marks=string.Join("     ",trials.Where(t=>Has("trial"+t.Section)).Select(t=>TrialReward(t.Section).Split('·')[0].Trim()));
 TextAt(string.Join("     ",relic.Where((s,i)=>Has("t"+i))),480,323,15,gold);
 if(marks!="")TextAt(marks,480,345,14,gold);
 if(Has("tuned"))TextAt("残响  ·  "+(Equipped("echoBlade")?"回锋":"浮羽")+"      1 回锋   /   2 浮羽",480,365,15,ice);
 TextAt("Esc  返回     M  地图     B  背包     F9  试玩反馈     Q  保存并回标题",480,406,16,ice);}
 if(mode=="end"){Box(0,0,960,540,ink);if(line.StartsWith("双")){Sprite(0,417,270,135);Sprite(1,543,270,135,-1);}
 TextAt(line,480,295,27,gold);TextAt(line.StartsWith("双")?"世间千万次错过，终换一次遥遥相逢。":"有些余音，仍留在未走过的路上。",480,357,16);TextAt("Enter   再入墟境",480,455);}
 if(introFade>0)Box(0,0,960,540,Color.FromArgb(introFade*10,5,8,17));
 }

 bool test;
 Bitmap frame=new Bitmap(960,540);
 readonly Bitmap[] scenes=new Bitmap[6];
 int renderWidth=960,renderHeight=540;
 void PaintLandscape(int zone){
  int index=underground&&mode!="menu"&&mode!="confirm"?5:zone;
  var image=scenes[index];
  if(image==null||image.Width!=renderWidth||image.Height!=renderHeight){
   if(image!=null)image.Dispose();
   image=new Bitmap(renderWidth,renderHeight,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var surface=Graphics.FromImage(image)){
    surface.InterpolationMode=InterpolationMode.HighQualityBilinear;
    surface.DrawImage(bg[zone],0,0,renderWidth,renderHeight);
    using(var tint=new SolidBrush(index==5?Color.FromArgb(112,7,15,24):Color.FromArgb(44,5,14,32)))
     surface.FillRectangle(tint,0,0,renderWidth,renderHeight);
   }
   scenes[index]=image;
  }
  var saved=g.Save();
  g.ResetTransform();
  g.DrawImageUnscaled(image,originX,originY);
  g.Restore(saved);
 }
 protected override void OnPaint(PaintEventArgs e){
  float sc=Math.Min(ClientSize.Width/960f,ClientSize.Height/540f);
  if(sc<=0)return;
  renderWidth=(int)Math.Round(960*sc);
  renderHeight=(int)Math.Round(540*sc);
  var surface=e.Graphics;
  var saved=surface.Save();
  if(ClientSize.Width!=renderWidth||ClientSize.Height!=renderHeight)surface.Clear(Color.Black);
  originX=(ClientSize.Width-renderWidth)/2;originY=(ClientSize.Height-renderHeight)/2;
  surface.TranslateTransform(originX,originY);
  surface.ScaleTransform(renderWidth/960f,renderHeight/540f);
  surface.SetClip(new Rectangle(0,0,960,540));
  Render(surface);
  surface.Restore(saved);
 }
 protected override void OnPaintBackground(PaintEventArgs e){}
 int originX,originY;
 volatile bool driving;
 void FrameLoop(){
  while(driving){
   double remaining=1000.0/60-(watch.Elapsed.TotalMilliseconds-System.Threading.Volatile.Read(ref last));
   if(remaining>0){System.Threading.Thread.Sleep(Math.Max(1,(int)remaining-1));continue;}
   QueueFrame();
   System.Threading.Thread.Sleep(1);
  }
 }
 Stopwatch watch=Stopwatch.StartNew();double last;
 int pendingFrame;
 void QueueFrame(){
  if(watch.Elapsed.TotalMilliseconds-System.Threading.Volatile.Read(ref last)<1000.0/60)return;
  if(System.Threading.Interlocked.Exchange(ref pendingFrame,1)!=0)return;
  try{BeginInvoke((Action)TickFrame);}
  catch(InvalidOperationException){System.Threading.Interlocked.Exchange(ref pendingFrame,0);}
 }
 [System.Runtime.InteropServices.DllImport("winmm.dll")]
 static extern uint timeBeginPeriod(uint resolution);
 [System.Runtime.InteropServices.DllImport("winmm.dll")]
 static extern uint timeEndPeriod(uint resolution);
 bool preciseTimer;
 bool feedbackOpen;
 void Survey(){
  feedbackOpen=true;
  held.Clear();
  try{
   using(var dialog=new Form()){
    dialog.Text="墟境余音 · 试玩反馈";
    dialog.StartPosition=FormStartPosition.CenterParent;
    dialog.ClientSize=new Size(510,375);
    dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
    dialog.Font=new Font("Microsoft YaHei",10);
    dialog.Controls.Add(new Label{Left=24,Top=18,Width=465,Height=47,Text="请根据刚才的实际体验填写。反馈仅保存在这台电脑的游戏目录里，请勿填写联系方式。"});
    var answers=new ComboBox[3];
    string[] questions={"还想继续玩吗？","走路和转向有多流畅？","最明显的卡顿发生在哪里？"};
    string[][] options={new[]{"想","不确定","不想"},new[]{"很流畅","偶尔卡顿","经常卡顿","还没体验"},new[]{"没有察觉","平地跑动","跳跃或下落","跨区域","战斗","其他"}};
    for(int i=0;i<3;i++){
     dialog.Controls.Add(new Label{Left=24,Top=74+i*37,Width=246,Height=28,Text=questions[i]});
     answers[i]=new ComboBox{Left=282,Top=70+i*37,Width=198,DropDownStyle=ComboBoxStyle.DropDownList};
     answers[i].Items.AddRange(options[i]);dialog.Controls.Add(answers[i]);
    }
    dialog.Controls.Add(new Label{Left=24,Top=190,Width=470,Height=25,Text="哪一刻让你想继续，或想停下来？（选填）"});
    var comment=new TextBox{Left=24,Top=218,Width=456,Height=75,Multiline=true,MaxLength=1000};
    dialog.Controls.Add(comment);
    var send=new Button{Text="保存到本机",Left=325,Top=315,Width=155,Height=37};
    dialog.Controls.Add(send);
    send.Click+=(sender,args)=>{
     if(answers.Any(a=>a.SelectedIndex<0)){MessageBox.Show(dialog,"请先完成三个选择题。");return;}
     var lines=questions.Select((q,i)=>q+" "+answers[i].Text).ToList();
     lines.Add("补充意见  "+comment.Text);
     try{
      string folder=Path.Combine(Application.StartupPath,"试玩反馈");
      Directory.CreateDirectory(folder);
      File.WriteAllLines(Path.Combine(folder,Guid.NewGuid().ToString("N")+".txt"),lines,System.Text.Encoding.UTF8);
      MessageBox.Show(dialog,"已保存到游戏目录的「试玩反馈」文件夹。");dialog.Close();
     }catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
    };
    dialog.ShowDialog(this);
   }
  }finally{feedbackOpen=false;held.Clear();last=watch.Elapsed.TotalMilliseconds;}
 }
 void TickFrame(){
  System.Threading.Interlocked.Exchange(ref pendingFrame,0);
  if(IsDisposed||Disposing)return;
  const double step=1000.0/60;
  double now=watch.Elapsed.TotalMilliseconds;
  if(feedbackOpen||WindowState==FormWindowState.Minimized){last=now;return;}
  if(now-last<step)return;
  last=Math.Max(last,now-step*4);
  do{Step();last+=step;}while(now-last>=step);
  MixMusic();Invalidate();
 }
 System.Windows.Media.MediaPlayer[] music;
 bool muted;
 int MusicCue(){
  if(mode=="menu"||mode=="confirm"||mode=="intro"||mode=="scene"||mode=="end")return 0;
  if(room==3&&!clear&&x>650)return 2;
  return 1;
 }
 void OpenMusic(){
  music=new System.Windows.Media.MediaPlayer[3];
  string[] tracks={"threshold","depths","presence"};
  for(int i=0;i<tracks.Length;i++){
   string path=Path.Combine(Application.StartupPath,"assets","music",tracks[i]+".wav");
   if(!File.Exists(path))continue;
   var player=new System.Windows.Media.MediaPlayer();
   player.Volume=0;
   player.MediaEnded+=(sender,args)=>{player.Position=TimeSpan.Zero;player.Play();};
   music[i]=player;
   player.Open(new Uri(path));player.Play();
  }
 }
 void MixMusic(){
  if(music==null)return;
  int cue=MusicCue();
  for(int i=0;i<music.Length;i++){
   var player=music[i];
   if(player==null)continue;
   double target=muted||i!=cue?0:mode=="pause"||mode=="bag"||mode=="map"?.24:.66;
   double difference=target-player.Volume;
   if(Math.Abs(difference)>.0001)player.Volume+=Math.Max(-.012,Math.Min(.012,difference));
  }
 }
 Echo(bool check){
 MakeStorm();test=check;Text="墟境余音";ClientSize=new Size(1152,648);MinimumSize=new Size(720,440);StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;
 save=Path.Combine(Application.StartupPath,"余音存档");
 if(!test)Directory.CreateDirectory(save);
 string file=Path.Combine(save,"stars");meta=!test&&File.Exists(file)?File.ReadAllText(file):"";
 int i=0;
 foreach(var s in "shell-corridor dream-marsh eclipsed-library abyssal-rift echo-sanctum".Split(' '))using(var b=new Bitmap("assets/scenes/"+s+".jpg"))bg[i++]=new Bitmap(b,1920,1080);
 i=0;foreach(var s in "aether irene lost-wanderer book-warden light-echo mute-priest dream-warden distorted-scholar final-priest".Split(' '))using(var b=new Bitmap("assets/actors/"+s+".png"))art[i++]=new Bitmap(b);
 KeyDown+=(s,e)=>{Press(e.KeyCode);e.SuppressKeyPress=true;};KeyUp+=(s,e)=>Release(e.KeyCode);
 Deactivate+=(s,e)=>{held.Clear();if(mode=="play")mode="pause";};
 FormClosing+=(s,e)=>{if((mode=="play"||mode=="pause")&&hp>0)Store();};
 FormClosed+=(s,e)=>{
  driving=false;if(preciseTimer)timeEndPeriod(1);
  if(cloudLayer!=null)cloudLayer.Dispose();
  if(music!=null)foreach(var player in music)if(player!=null)player.Close();
  foreach(var image in scenes)if(image!=null)image.Dispose();
 };
 if(!test)Shown+=(s,e)=>{
  OpenMusic();preciseTimer=timeBeginPeriod(1)==0;last=watch.Elapsed.TotalMilliseconds;
  driving=true;
  var driver=new System.Threading.Thread(FrameLoop){IsBackground=true};
  driver.Start();
 };
 }
 void CheckMiddleScenes(Graphics surface){
 {
  EnterRoom(12,false);Arrive();
  if(mode!="scene"||sceneKind!=1)throw new Exception("echo cinematic");
  Render(surface);Step();Press(Keys.Escape);Release(Keys.Escape);
  if(mode!="play"||!Has("trace"))throw new Exception("echo cinematic skip");
  EnterRoom(11,false);flags.Remove("intro2");x=700;
  TriggerStory();
  if(mode!="scene"||sceneKind!=2)throw new Exception("boss cinematic");
  Render(surface);Step();Press(Keys.Space);Release(Keys.Space);
  if(mode!="play")throw new Exception("boss cinematic skip");
  EnterRoom(18,false);x=325;TriggerStory();
  if(mode!="scene"||sceneKind!=3)throw new Exception("ritual cinematic");
  Render(surface);EndScene();
  if(mode!="talk"||choice!="npc")throw new Exception("ritual interaction");
  int saved=r;EnterRoom(18,false);
  if(r!=saved||mode!="play")throw new Exception("ritual return");
 }
}
void CheckWeaponMapAndRoute(Graphics surface){
 for(int id=4;id<weaponNames.Length;id++){
  EnterRoom(weaponSections[id],false);
  x=weaponX[id];y=weaponY[id];
  if(!tiles.Any(tile=>tile.k==0&&tile.y==y&&x>=tile.x&&x<=tile.x+tile.w))
   throw new Exception("weapon landing "+id);
  if(!ActionAt().StartsWith("拾取"))throw new Exception("weapon interaction "+id);
  Use();
  if(!OwnWeapon(id))throw new Exception("weapon unlock "+id);
  AssignWeapon(0,id);flags.Remove("activeB");dir=1;
  foes.Clear();
  var forward=new Enemy{x=x+64,home=x+64,y=y,life=6,max=6};
  var behind=new Enemy{x=x-60,home=x-60,y=y,life=6,max=6};
  foes.Add(forward);foes.Add(behind);
  StartWeaponAttack();
  if(id==4&&(forward.life!=5||behind.life!=6)||id==5&&(forward.life!=5||behind.life!=5))
   throw new Exception("new weapon strike "+id);
  if(id==6&&waves.Count(w=>w.kind==5)!=3||id==7&&waves.Count(w=>w.kind==6)!=1)
   throw new Exception("new weapon projectile "+id);
  Render(surface);
 }
 AssignWeapon(0,0);AssignWeapon(1,0);
 EnterRoom(9,false);x=weaponX[2];y=weaponY[2];Use();
 if(!OwnWeapon(2)||slotB!=2||ActionAt().StartsWith("拾取"))throw new Exception("weapon pickup");
 for(int id=1;id<4;id++)if(OwnWeapon(id))AssignWeapon(1,id);
  flags.Add("weapon1");flags.Add("weapon2");flags.Add("weapon3");AssignWeapon(0,1);AssignWeapon(1,3);
 EnterRoom(9,false);
 Enemy practice=new Enemy{x=620,home=620,y=460,life=6,max=6};
 foes.Add(practice);x=520;dir=1;
 StartWeaponAttack();
 if(practice.life!=5)throw new Exception("scythe reach");
 mode="play";Press(Keys.Q);Release(Keys.Q);
  if(weapon!=3||activeSlot!=1)throw new Exception("weapon quick swap");
 x=practice.x-90;attack=0;StartWeaponAttack();
 if(practice.life!=5)throw new Exception("hammer windup");
 for(int i=0;i<18&&practice.life==5;i++)Step();
 if(practice.life!=2)throw new Exception("hammer impact");
 EnterRoom(9,false);x=returnSwitches[1];Use();if(!Has("bridge9"))throw new Exception("route lever");
 x=900;y=460;vy=0;Step();if(!ground||y!=460)throw new Exception("bridge collision");
 cam=r*W+x-425;Render(surface);
 mode="map";mapZone=2;Render(surface);Press(Keys.Right);Release(Keys.Right);
 if(mapZone!=3)throw new Exception("map browse");
 mode="bag";bagCursor=2;Render(surface);Press(Keys.D1);Release(Keys.D1);
 if(slotA!=2)throw new Exception("bag assign");mode="play";Press(Keys.Q);Release(Keys.Q);StartWeaponAttack();if(!waves.Any(w=>w.kind==4))throw new Exception("staff projectile");
 checkpoint=5;test=false;Directory.CreateDirectory(save);Store();EnterRoom(4,false);LoadRun(true);test=true;File.Delete(slot);Directory.Delete(save);
 if(slotA!=2||!Has("bridge9")||r!=5)throw new Exception("equipment save");
}
void CheckAddedContent(Graphics surface){
  EnterRoom(0,false);held.Add(Keys.D);
  for(int frame=0;frame<160;frame++){Step();if(frame%12==0)Render(surface);}
  held.Clear();
  if(!Has("sawWatcher"))throw new Exception("opening watcher");
  x=683;y=226;vy=9;cd=32;dive=22;ground=false;
  for(int frame=0;frame<12&&bounce<=0;frame++)Step();
  if(bounce<=0||vy>=0)throw new Exception("bell bounce");
  x=856;y=237;Use();
  if(mode!="talk"||choice!="tune")throw new Exception("opening reward");
  Render(surface);Decide(true);
  if(!Equipped("echoBlade"))throw new Exception("blade choice");
  x=857;y=237;combo=1;chain=20;attack=0;dash=0;dive=0;hitStop=0;held.Add(Keys.J);
  Step();held.Clear();
  if(!waves.Any(w=>w.kind==3))throw new Exception("third strike blade");
  mode="pause";Press(Keys.D2);Release(Keys.D2);mode="play";
  if(!Equipped("echoStep")||Equipped("echoBlade"))throw new Exception("switch echo");
  EnterRoom(0,false);x=683;y=245;vy=10;cd=32;dive=22;
  for(int frame=0;frame<8&&bounce<=0;frame++)Step();
  if(cd>0||bounce<=0)throw new Exception("bounce cooldown");
  EnterRoom(5,false);
  Enemy statue=foes.First(f=>f.mimic);UpdateEnemy(statue);
  if(statue.reveal!=0||CanStrike(statue))throw new Exception("mimic disguise");
  x=statue.x-120;UpdateEnemy(statue);
  if(statue.reveal!=1||!CanStrike(statue))throw new Exception("mimic wake");
  foreach(Trial trial in trials){
   EnterRoom(trial.Section,false);x=trial.X;y=trial.Y;Use();
   if(!TrialActive)throw new Exception("trial interaction "+r);
   trialTime=1;UpdateExtras();
   if(TrialActive||Has("trial"+r))throw new Exception("trial expiry "+r);
   Use();hp=60;mind=70;
   for(int i=0;i<trial.Nodes.Length;i+=2){
    x=trial.Nodes[i];y=trial.Nodes[i+1];
    if(r==9||r==13){
     UpdateExtras();
     if(trialStep!=i/2)throw new Exception("trial condition "+r);
    }
    if(r==9)sense=30;
    if(r==13)dash=6;
    UpdateExtras();sense=dash=0;
   }
   if(TrialActive||!Has("trial"+r)||hp!=90||mind!=95)throw new Exception("trial reward "+r);
   Render(surface);
  }
 }
 void CheckPits(Graphics canvas){
  foreach(int id in new[]{0,5,12}){
   EnterRoom(id,false);if(mode=="scene")EndScene();
   held.Clear();Press(Keys.D);Step();Release(Keys.D);
   if(vx<6)throw new Exception("start");
   Step();if(vx!=0)throw new Exception("stop");
   x=mouth;Use();
   for(int i=0;i<260&&y<depth;i++){
    if(ground){Press(Keys.S);Press(Keys.Space);}
    Step();held.Clear();
   }
   if(!underground||y!=depth)throw new Exception("descent "+id+" "+y);
   Render(canvas);
   x=1120;y=depth-116;Use();if(!Has("well"+id))throw new Exception("fragment");Decide(true);
   x=1750;y=depth;Use();if(underground||y!=460)throw new Exception("exit");
  }
  flags.Clear();
 }
 void CheckClimbs(){
  for(hero=0;hero<2;hero++)for(int zone=0;zone<5;zone++){
   EnterRoom(heights[zone],false);
   if(mode=="scene")EndScene();
   held.Clear();x=climbs[zone][0];y=zone==0?237:164;
   for(int i=1;i<=8;i++){
    float target=climbs[zone][i];
    Press(Keys.Space);
    for(int n=0;n<97;n++){
     if(n==21&&i==1){Release(Keys.Space);Press(Keys.Space);}
     held.Remove(Keys.D);held.Remove(Keys.A);
     if(Math.Abs(target-x)>7)held.Add(target>x?Keys.D:Keys.A);
     Step();
     if(n>21&&ground)break;
    }
    held.Clear();
    if(!ground||Math.Abs(y-ClimbHeight(zone,i))>2)throw new Exception("climb "+zone+" "+i+" "+x+" "+y+" "+mode);
   }
   Use();if(!Has("high"+zone))throw new Exception("summit");
   Decide(true);mapZone=zone;TravelToSummit();Step();
   if(!ground||!OnSummit())throw new Exception("travel");
  }
  hero=0;flags.Clear();
 }
 void Check(){
 save=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(save);test=false;checkpoint=5;hp=62;Store();LoadRun(true);if(r!=5||hp!=62||mode!="play")throw new Exception("save");File.Delete(slot);Directory.Delete(save);test=true;mode="menu";using(var gg=Graphics.FromImage(frame)){
 Render(gg);
 CheckAddedContent(gg);
 CheckPits(gg);CheckClimbs();CheckMiddleScenes(gg);CheckWeaponMapAndRoute(gg);
 for(hero=0;hero<2;hero++){
 LoadRun(false);
 if(mode!="intro"||introFrame!=0)throw new Exception("new run introduction");
 if(hero==0){
  for(int f=0;f<IntroDuration;f++){Step();if(f%33==9)Render(gg);}
  if(mode!="play"||introFade<=0||r!=0)throw new Exception("intro handoff");
 }else{
  for(int f=0;f<657;f++){Step();if(f%40==12)Render(gg);}
  Press(Keys.Escape);Release(Keys.Escape);
  if(mode!="play"||introFade<=0||r!=0)throw new Exception("intro skip");
 }
 Press(Keys.Space);Step();if(y>=460)throw new Exception("jump");
 Release(Keys.Space);if(vy<-5.5f)throw new Exception("short jump");
 for(int i=0;i<7;i++)Step();
 Press(Keys.Space);Step();if(air!=1||airTurn<=0)throw new Exception("air jump");
 Release(Keys.Space);for(int i=0;i<48;i++)Step();
 if(!ground||y!=460)throw new Exception("landing");
 EnterRoom(2,false);x=W-2;vx=6;held.Add(Keys.D);Step();held.Clear();
 if(r!=2||x>=W)throw new Exception("seal collision");
 for(int j=0;j<20;j++){
 EnterRoom(j,false);Render(gg);if(mode=="scene")EndScene();if(mode=="talk")Decide(true);
 if(npc){x=302;Use();if(mode=="scene"){Render(gg);EndScene();}if(mode=="talk")Decide(true);}
 if(j==18){x=325;Use();if(mode=="scene"){Render(gg);EndScene();}if(mode!="talk")throw new Exception("priest");Decide(true);}
 if(page){x=1150;y=158;Use();Decide(true);}
 if(room==2){x=1525;y=268;Use();if(locked)throw new Exception("gate");}
 if(room==3){x=1060;ifr=600;held.Add(Keys.J);for(int k=0;k<400&&!clear;k++){Step();if(mode=="scene")EndScene();if(k%30==0){cam=r*W+Math.Max(0,x-425);Render(gg);}}held.Clear();if(r!=j||!clear)throw new Exception("fight "+j);}
 if(j<19){
 x=W-2;y=460;vx=5;vy=0;hitStop=0;ifr=90;held.Add(Keys.D);
 float before=cam=r*W+x-425;Step();held.Clear();
 if(mode=="scene")EndScene();
 if(r!=j+1||x<0||x>10||!ground||Math.Abs(cam-before)>20)throw new Exception("seam "+j);
 Render(gg);
 x=1;vx=-5;held.Add(Keys.A);Step();held.Clear();
 if(r!=j||x<W-10)throw new Exception("reverse seam "+j);
 }else{x=1900;Use();Decide(true);}
 }
 if(count!=7||!meta.Contains((hero*3+2).ToString()))throw new Exception(line+" "+count+" r="+r+" x="+x+" mode="+mode+" "+data);
 Render(gg);
 }
 }}
 [STAThread]static int Main(string[] args){
 bool check=args.Contains("--check");
 try{Directory.SetCurrentDirectory(Application.StartupPath);Application.EnableVisualStyles();var f=new Echo(check);if(check)f.Check();else Application.Run(f);return 0;}
 catch(Exception e){if(check)Console.Error.WriteLine(e);else MessageBox.Show(e.Message,"墟境余音");return 1;}}
}






