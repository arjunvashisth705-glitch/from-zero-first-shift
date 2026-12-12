using System;
using FromZero;
using System.Text.Json;
static class LedgerTests {
 static int tests;
 static void Check(bool b,string name){if(!b)throw new Exception(name);tests++;Console.WriteLine("PASS "+name);}
 static Product p=new Product{id="shampoo",cost=7.1f,price=12.45f};
 static OrderLedger Setup(bool express=false,int n=2){
   var l=new OrderLedger();Check(l.Accept(p,0,n,"Maya",express),"accept");
   Check(!l.Pack()&&!l.Bill()&&!l.Deliver(),"out-of-order actions rejected");
   Check(l.Purchase(p),"purchase");
   Check(!l.Purchase(p),"duplicate purchase rejected");
   Check(l.Receive(),"receive");
   for(int i=0;i<n;i++)Check(l.StockOne(),"stock unit "+i);
   Check(!l.StockOne(),"stock duplication rejected");
   for(int i=0;i<n;i++){Check(l.PickOne(),"pick unit "+i);Check(!l.PickOne(),"can't pick while carrying");Check(!l.Pack(),"can't pack while carrying");Check(l.PlacePicked(),"place unit "+i);}
   Check(l.Pack(),"pack");Check(!l.Pack(),"duplicate carton rejected");Check(l.Bill(),"bill");
   return l;
 }
 public static void Main(){
   var l=Setup();Check(l.cash==23520&&l.invoice==2490,"cent exact purchase, carton and invoice");Check(l.Load(),"load van");Check(!l.Deliver(),"can't deliver loaded van");Check(l.Unload(),"unload");Check(l.Deliver(),"delivery settlement");Check(l.cash==26010&&l.Profit==1010&&l.completed==1&&l.trust==1,"correct cash/profit/trust");Check(!l.Deliver(),"duplicate delivery rejected");Check(l.Valid(),"save validity");
   l=Setup(true);Check(l.Load()&&l.Unload(),"priority load");l.Tick(181);Check(l.Deliver()&&l.reward==0&&l.cash==26010,"late no bonus, no financial penalty");
   l=Setup(true);Check(l.Courier(450),"courier dispatched");Check(l.courierInTransit&&!l.Deliver()&&!l.Reload(),"no courier double delivery");Check(!l.Tick(14)&&l.Tick(1),"tracked transit delay");Check(l.cash==25960&&l.Profit==960&&l.completed==1,"courier fee and timely bonus accounted");
   l=Setup();Check(l.Load(),"resume van");var options=new JsonSerializerOptions{IncludeFields=true};var saved=JsonSerializer.Serialize(l,options);var read=JsonSerializer.Deserialize<OrderLedger>(saved,options);Check(read.Valid()&&read.parcelLoaded&&read.Unload()&&read.Deliver(),"save roundtrip and parcel ownership");
   l=new OrderLedger{cash=0};Check(!l.Accept(p,0,2,"Maya",false),"working capital check");
   l=new OrderLedger();l.inventory[0]=2;Check(l.Accept(p,0,2,"Maya",false)&&l.phase==Phase.Pick,"existing stock bypasses supplier");l.inventory[0]=-1;Check(!l.Valid(),"negative inventory invalid");
   Console.WriteLine("Passed "+tests+" ledger assertions.");
 }
}
