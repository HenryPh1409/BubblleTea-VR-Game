namespace MoriTeaV8
{
    // Both the desktop display and headset read this single ticket state.
    public sealed class MoriOrder
    {
        public MoriCareer Career { get;private set; }
        public int TicketId { get;private set; }
        public int LastPayment { get;private set; }
        public bool Training { get;private set; }
        public void LoadCareer(MoriCareer save){
            Career=save;Training=false;Reset();
            if(save.Complete)Change(Phase.Complete);
        }
        public enum Phase { Greeting, Preparing, Handoff, Taste, Review, Leaving, Complete }
        public Phase State { get;private set; }
        public int index {get;private set;}
        public bool LastAccepted {get;private set;}
        public readonly MoriShakeCycle Cycle=new MoriShakeCycle();
        public bool cup,tea,topping,ice;
        public bool shaken {get {return Cycle.Finished;}}
        public bool sealedCup {get {return Cycle.Sealed;}}
        public bool delivered {get {return State>=Phase.Handoff;}}
        public int Area {get {return Career==null||Training?0:Career.District;}}
        bool SmallBoba=>Career!=null&&!Training&&Career.DrinkCount==1&&TicketId%2==1;
        public bool Large=>(index==0&&!SmallBoba)||(index==1&&Area==2);
        public bool NeedIce=>index!=2;
        public bool HasTopping=>index!=2;
        public bool Berry=>SmallBoba||(index==1&&Area==2&&TicketId%2==1);
        public TeaStation Topping=>Berry?TeaStation.StrawberryBoba:(TeaStation)(3+index);
        public bool Double=>Career!=null&&!Training&&Career.level==5;
        public bool FirstHalf=>Double&&TicketId%2==0;
        public bool TimeUp=>State==Phase.Complete&&Career!=null&&Career.expired&&!Career.won;
        public bool SpeedMiss {get;private set;}
        public bool ReadyToShake {get {return State==Phase.Preparing && !Animating && cup && tea && (!HasTopping||topping) && (!NeedIce||ice) && !Cycle.Running && !shaken;}}
        public const float ServeTime=.86f, ExitTime=.38f;
        public float age {get;private set;}
        public int action {get;private set;}=-1;
        public float actionTime {get;private set;}
        public float actionLength {get {return action==2?1.25f:action<2?.8f:1f;}}
        public bool Animating {get {return action>=0;}}
        static readonly string[] guests={"Hana", "Leo", "Mei", "Ivy", "Jun", "Linh", "Nia", "Kai", "Rina"};
        public static readonly string[] Drinks={"Bubble tea","Mango juice","Black tea"};
        static readonly string[] requests={"A large bubble tea with pearls and ice, please.","Mango juice with mango jelly and ice, please.","Black tea, please. No ice or toppings."};
        static readonly string[] thanks={"Those pearls look great!","I love mango!","Just how I like it!"};
        static readonly string[] reviews={"So chewy. Thank you!","Fresh and fruity!","Smooth and fragrant!"};
        public int Look {get{return Career==null||Training?index:Career.Look(TicketId);}}
        public string Customer {get{return guests[Look];}}
        public string Fruit=>!HasTopping?"Plain":Berry?"Strawberry boba":index==0?"Pearls":"Mango jelly";
        string OrderName(int n){
            int kind=Career.GuestAt(n);
            return kind==1&&n%2==1?"mango juice with strawberry boba":Drinks[kind].ToLowerInvariant();
        }
        public string Dialogue {get{
            switch(State){
                case Phase.Greeting:
                    if(FirstHalf)return "Two drinks, please! "+OrderName(TicketId)+" and "+OrderName(TicketId+1)+".";
                    if(Double)return "One more, please! "+OrderName(TicketId)+".";
                    if(SmallBoba)return "Medium bubble tea with strawberry boba and ice, please.";
                    return requests[index];
                case Phase.Handoff:case Phase.Taste:return FirstHalf?"Thanks! One more to go.":thanks[index];
                case Phase.Review:return reviews[index];
                case Phase.Leaving:return "See you next time!";
                case Phase.Complete:return TimeUp?"Time up":"Level complete!";
                default:return "";
            }
        }}
        public string Ticket=>Drinks[index];
        public int Total {get{return 6+(HasTopping?1:0)+(NeedIce?1:0);}}
        public int Step {get{
            if(State==Phase.Greeting)return 0;
            if(delivered)return Total;
            if(!cup)return 1;
            if(!tea)return 2;
            if(HasTopping&&!topping)return 3;
            if(NeedIce&&!ice)return 4;
            if(!shaken)return Total-3;
            if(!sealedCup)return Total-2;
            return Total-1;
        }}
        public int Station(int i){
            if(i==0||i>=Total-1)return 9;
            if(i==1)return Large?1:0;
            if(i==2)return 2;
            if(i==3&&HasTopping)return (int)Topping;
            if(i==4&&NeedIce)return 6;
            return i==Total-3?7:8;
        }
        public string Row(int i){
            if(i==0)return "Take order";
            if(i==1)return Large?"Large cup":"Medium cup";
            if(i==2)return index==0?"Milk tea":Ticket;
            if(i==3&&HasTopping)return Fruit;
            if(i==4&&NeedIce)return "Ice";
            if(i==Total-3)return "Shake   "+Cycle.Count+"/"+MoriShakeCycle.Target;
            if(i==Total-2)return Cycle.Sealing?"Seal   "+Cycle.Remaining.ToString("0.0")+" s":"Seal";
            return "Serve";
        }
        public string Goal {get{
            if(State==Phase.Handoff)return "Passing the drink";
            if(State==Phase.Taste)return "Ask how it tastes";
            if(State==Phase.Review)return "Say goodbye";
            if(State==Phase.Leaving)return "See you soon!";
            if(State==Phase.Complete)return "View results";
            return Row(Step);
        }}
        void Change(Phase next){State=next;age=0;}
        public void Reset(bool next=false){
            LastPayment=0;SpeedMiss=false;
            if(Career!=null&&!Training){TicketId=Career.sold;index=Career.Guest;}
            else if(next)index=(index+1)%3;
            cup=tea=topping=ice=LastAccepted=false;
            action=-1;actionTime=0;Cycle.Reset();Change(Phase.Greeting);
        }
        public void Practice(){
            Training=true;index=0;Reset();Change(Phase.Preparing);cup=tea=topping=true;ice=NeedIce;
        }
        public void Tick(float dt){
            if(dt<=0)return;
            if(Career!=null&&!Training&&State!=Phase.Complete){
                int result=Career.Advance(dt,!delivered);
                if(result!=0){
                    Cycle.Reset();action=-1;Reset();
                    if(result==1)Change(Phase.Complete);
                    else SpeedMiss=true;
                    return;
                }
            }
            age+=dt;
            if(Animating){
                actionTime+=dt;
                if(actionTime>=actionLength){
                    if(action<2)cup=true;
                    else if(action==2)tea=true;
                    else if(action==6)ice=true;
                    else topping=true;
                    action=-1;
                }
            }
            if(State==Phase.Handoff && age>=ServeTime){
                if(FirstHalf){Reset(true);return;}
                Change(Phase.Taste);return;
            }
            if(State==Phase.Taste&&age>=.72f){Change(Phase.Review);return;}
            if(State==Phase.Review&&age>=.72f){Change(Phase.Leaving);return;}
            if(State==Phase.Leaving && age>=ExitTime){
                if(Training)Practice();
                else if(Career==null?index==2:Career.Complete)Change(Phase.Complete);
                else Reset(true);
            }
        }
        string Accept(string text){LastAccepted=true;return text;}
        public string Press(TeaStation s,float sealSeconds=3){
            LastAccepted=false;
            int id=(int)s;
            if(State==Phase.Complete){
                if(Career!=null)return "Choose another level.";
                if(s!=TeaStation.Delivery)return "Start a new shift at 10.";
                index=0;Reset();return Accept("Welcome back!");
            }
            if(State==Phase.Handoff || State==Phase.Leaving)return Goal;
            if(State!=Phase.Preparing){
                if(s!=TeaStation.Delivery)return "Talk to "+Customer+" at 10.";
                if(State==Phase.Greeting){if(Career!=null&&!Training)Career.StartClock();SpeedMiss=false;Change(Phase.Preparing);return Accept("Order accepted. "+Ticket+".");}
                if(State==Phase.Taste){Change(Phase.Review);return Accept("How does it taste?");}
                if(State==Phase.Review){Change(Phase.Leaving);return Accept("Have a lovely day!");}
            }
            if(Animating)return "Finishing "+Row(Step).ToLower()+".";
            if(Cycle.Sealing)return "Sealing in progress.";
            if(s==TeaStation.Delivery){
                if(!sealedCup)return "Seal the drink before serving.";
                if(Career!=null&&!Training){
                    LastPayment=Career.Pay(index,TicketId);
                    if(LastPayment==0)return "Order already paid.";
                }
                Change(Phase.Handoff);
                return Accept(LastPayment>0?"Sold!   +"+LastPayment+" coins":"Enjoy your drink!");
            }
            if(Cycle.Running)return "Shake the cup back and forth.";
            if(sealedCup)return "Take the sealed cup to 10.";
            if(s==TeaStation.Sealer){
                if(!Cycle.StartSeal(Career!=null&&Career.seal&&!Training?sealSeconds*.5f:sealSeconds))return "Locked. Finish eight shakes at 08.";
                return Accept("Sealing...");
            }
            if(s==TeaStation.Shaker && ReadyToShake)return "Grab the shaker.";
            if(id!=Station(Step))return "Next   "+(Station(Step)+1).ToString("00")+"   "+Row(Step);
            action=id;actionTime=0;return Accept(Row(Step));
        }
    }
}
