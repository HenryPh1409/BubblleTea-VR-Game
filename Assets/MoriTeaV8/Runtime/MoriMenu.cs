namespace MoriTeaV8 {
    // A shared vertical menu works with a keyboard, thumbstick or two bare hands.
    public sealed class MoriMenu {
        public enum Page { Closed, Store, Levels, Result, Confirm }
        public Page Active {get;private set;}
        public int Selected {get;private set;}
        public int Count {get;private set;}
        public string Heading {get;private set;}
        public string Description {get;private set;}
        public readonly string[] Rows=new string[10];
        readonly int[] actions=new int[10];
        readonly MoriCareer c;
        readonly MoriOrder order;
        int pending;
        public bool Open {get{return Active!=Page.Closed;}}
        public MoriMenu(MoriCareer career,MoriOrder ticket){c=career;order=ticket;}
        void Row(string label,int action){actions[Count]=action;Rows[Count++]=label;}
        public void Move(int d){if(Count>0)Selected=(Selected+Count+d)%Count;}
        string Cost(bool owned,int coins){return owned?"Owned":coins+" coins";}
        public void Show(Page page){
            Active=page;Selected=Count=0;
            if(page==Page.Closed)return;
            if(page==Page.Result){
                Heading=!c.won?"Time up!":c.level==5?"All cafes complete!":"Level "+c.level+" complete!";
                Description=c.Breakdown+"\n"+c.sold+" sold     +"+c.revenue+" sales"+(c.bonus>0?"     +20 first clear":"");
                if(!c.won)Row("Retry level "+c.level,24);
                if(c.won&&c.Available(c.level+1))Row("Next level     "+(c.level+1),22);
                Row(c.won&&c.level<5&&!c.Available(c.level+1)?"Upgrades / Open the next cafe":"Upgrades",20);
                Row("Level map and replays",23);
                if(c.won)Row("Replay this level",24);
            }else if(page==Page.Store){
                Heading="Upgrades";
                Description="Equipment carries over to every cafe.";
                Row("Waiting table  "+c.tables+"/2    +5 per sale     "+Cost(c.tables==2,c.TableCost),0);
                Row("Tip jar     +10 per sale     "+Cost(c.jar,90),1);
                Row("Quick sealer     Half the time     "+Cost(c.seal,120),2);
                if(c.branches<3){
                    int k=c.branches;
                    Row("Open "+MoriCareer.Names[k]+"     "+MoriCareer.Rent[k]+" coins",3);
                }
                Row("Level map and replays",23);
                Row(order.State==MoriOrder.Phase.Complete?"View results":"Resume service",26);
            }else if(page==Page.Levels){
                Heading="Level map";
                Description="Serve until 0:00. Meet the goal for a 20-coin first clear.";
                for(int i=1;i<=5;i++){
                    string state=!c.Available(i)?"Locked":i==c.level&&order.State!=MoriOrder.Phase.Complete?"Resume":i<=c.cleared?"Replay":"Start";
                    Row(i.ToString("00")+"     "+MoriCareer.Titles[i-1]+"    /    "+MoriCareer.Goals[i-1]+"    /    "+MoriCareer.Clock(MoriCareer.Seconds[i-1])+"     "+state,40+i);
                }
                Row("Back to upgrades",20);
                Selected=c.level-1;
            }else{
                Heading="Start level "+pending+"?";
                Description="End this shift and keep your coins and upgrades.";
                Row("Cancel",23);Row("Start level "+pending,25);
            }
        }
        public void Back(){
            if(Active==Page.Confirm)Show(Page.Levels);
            else if(Active==Page.Levels)Show(Page.Store);
            else Show(order.State==MoriOrder.Phase.Complete?Page.Result:Page.Closed);
        }
        public bool Choose(int index=-1){
            if(index>=0&&index<Count)Selected=index;
            if(!Open||Count==0)return false;
            int a=actions[Selected];
            if(a>=0&&a<4){
                bool owned=a==0?c.tables==2:a==1?c.jar:a==2?c.seal:false;
                if(owned){Description="Already installed.";return false;}
                if(a==3&&c.cleared<2*c.branches){Description="Clear level "+2*c.branches+" to open this cafe.";return false;}
                if(c.Buy(a)){
                    int k=Selected;Show(Page.Store);Selected=k;
                    Description=a==0?"New seats and 5 extra coins on every sale.":a==3?"Cafe opened. Select it on the level map.":"Installed. Enjoy your upgrade!";
                }else Description="Earn more coins by serving drinks or replaying a level.";
                return false;
            }
            if(a==20){Show(Page.Store);return false;}
            if(a==23){Show(Page.Levels);return false;}
            if(a==26){Back();return false;}
            if(a>=41){
                pending=a-40;
                if(!c.Available(pending)){
                    Description=pending>c.branches*2?"Open the cafe in Upgrades first.":"Finish the previous level first.";
                    return false;
                }
                if(order.State!=MoriOrder.Phase.Complete){
                    if(pending==c.level){Show(Page.Closed);return false;}
                    if(c.started||order.State!=MoriOrder.Phase.Greeting){Show(Page.Confirm);return false;}
                }
            }else if(a==22)pending=c.level+1;
            else if(a==24)pending=c.level;
            if(c.StartLevel(pending)){Show(Page.Closed);return true;}
            return false;
        }
    }
}
