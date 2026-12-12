using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FromZero {
 public enum Station { Terminal, Supply, Receiving, Shelf, Packing, Invoice, Van, Doorstep, Courier }
 public sealed class Interaction : MonoBehaviour { public Station type; }
 public sealed class WorkshopGame : MonoBehaviour {
    public static WorkshopGame Instance;
    
    OrderLedger ledger=new OrderLedger(); Catalog catalog;
    Camera cam; CharacterController player; Transform hand,held,vehicle,door,customer; DeliveryMotor motor;
    GameObject root; Canvas canvas; RectTransform hud, menu, mobile; Text objective, hint, cashText, notification, directionText; 
    float yaw,pitch,vertical, noticeUntil, autosave, readyAt, sensitivity=1.4f; Vector3 velocity;
    bool started, paused, driving, supplyCarried, itemCarried, parcelCarried; int slot=1;
    [Serializable] class SaveRecord { public int version=1;public OrderLedger ledger; public Vector3 playerPosition,vehiclePosition;public float yaw,vehicleYaw;public bool wasDriving; }
    Vector2 touchMove,touchLook; bool touchBrake; bool touchMode;
    Material brick,plaster,asphalt,wood,steel,glass,cardboard,white,green,black; Transform stockVisual,packVisual;
    readonly System.Collections.Generic.Dictionary<Station,Vector3> points=new System.Collections.Generic.Dictionary<Station,Vector3>();
    readonly string[] customers={"Maya Chen","Sofia Bennett","Leila Grant"};
    readonly string[] lines={"I love that you came yourself. Reliability matters more than promises.","You made it before my studio closed. I'd recommend you to my clients.","A small business with a personal touch. That's what I was looking for."};
    readonly Vector3[] doorstep={new Vector3(19,0,7),new Vector3(24,0,24),new Vector3(-21,0,26)};
    Product Selected=>catalog.products[ledger.productIndex];
    string SavePath=>Path.Combine(Application.persistentDataPath,"fromzero-unity-slot-"+slot+".json");
    void Awake(){
      Instance=this; touchMode=Application.isMobilePlatform;
      var data=Resources.Load<TextAsset>("Data/catalog"); catalog=JsonUtility.FromJson<Catalog>(data.text);
      QualitySettings.vSyncCount=0; Application.targetFrameRate=touchMode?30:60;sensitivity=PlayerPrefs.GetFloat("lookSensitivity",1.4f);AudioListener.volume=PlayerPrefs.GetFloat("masterVolume",1);
      BuildWorld(); BuildUI(); var quality=PlayerPrefs.GetInt("qualityPreset",touchMode?0:1);ApplyQuality(quality==1); ShowTitle();
    }
    void BuildWorld(){
      root=new GameObject("Harbor Street / starter district");
      brick=Mat("Brick",new Color(.64f,.49f,.39f),"masonry",.22f);plaster=Mat("Plaster",new Color(.77f,.73f,.63f),"plaster",.22f);
      asphalt=Mat("Asphalt",new Color(.19f,.22f,.24f),"asphalt",.18f);wood=Mat("Wood",new Color(.58f,.44f,.31f),"wood",.32f);
      steel=Mat("Graphite steel",new Color(.21f,.25f,.27f),"steel",.45f);glass=Mat("Blue grey windows",new Color(.36f,.57f,.66f),null,.83f);
      cardboard=Mat("Kraft",new Color(.57f,.41f,.24f),"cardboard",.12f);white=Mat("Ivory",new Color(.88f,.87f,.79f),null,.25f);
      green=Mat("Grass",new Color(.29f,.38f,.23f),"grassdetail",.1f);black=Mat("Rubber",new Color(.045f,.05f,.055f),null,.12f);
      Box("Ground",new Vector3(0,-.19f,16),new Vector3(100,.3f,100),green);
      Box("Harbor Street",new Vector3(0,-.02f,8),new Vector3(95,.1f,7),asphalt);
      Box("North Lane",new Vector3(10,-.01f,26),new Vector3(7,.1f,43),asphalt);
      Box("Garden Road",new Vector3(0,-.01f,19),new Vector3(95,.1f,7),asphalt);
      for(int i=-42;i<45;i+=7){Box("Lane paint",new Vector3(i,.05f,8),new Vector3(2.5f,.015f,.1f),white,false);}
      for(int i=-38;i<=38;i+=10){Prop("street_lamp_01",new Vector3(i,0,3.6f),new Vector3(.5f,3.7f,.5f)); if(i%20==2)Prop("tree_small_02",new Vector3(i,0,13),new Vector3(3,4,3));}
      Box("Store forecourt",new Vector3(-7,.05f,1),new Vector3(15,.15f,6),plaster);
      // Enterable room, real doorway; no loading/mission barrier.
      Box("Workshop floor",new Vector3(-7,.05f,-7),new Vector3(15,.15f,12),plaster);
      Box("Back wall",new Vector3(-7,1.8f,-13),new Vector3(15,3.6f,.3f),brick);
      Box("West wall",new Vector3(-14.5f,1.8f,-7),new Vector3(.3f,3.6f,12),brick);
      Box("East wall",new Vector3(.5f,1.8f,-7),new Vector3(.3f,3.6f,12),brick);
      Box("Roof",new Vector3(-7,3.7f,-7),new Vector3(15.5f,.3f,12.6f),steel);
      Box("Front left",new Vector3(-11.2f,1.8f,-1),new Vector3(6.6f,3.6f,.3f),brick);
      Box("Front right",new Vector3(-2.4f,1.8f,-1),new Vector3(5.8f,3.6f,.3f),brick);
      Box("Door lintel",new Vector3(-7,3.12f,-1),new Vector3(2.5f,1,.32f),steel);
      Box("Canopy",new Vector3(-7,3.2f,.15f),new Vector3(7,.18f,2.35f),steel);
      Label("FROM ZERO  /  WORKSHOP",new Vector3(-7,3.38f,-.78f),Quaternion.identity,0.24f);
      Prop("metal_office_desk",new Vector3(-11,0,-3.8f),new Vector3(2.2f,.85f,.85f));
      Prop("classic_laptop",new Vector3(-11,.85f,-3.8f),new Vector3(.55f,.38f,.45f)); Point(Station.Terminal,new Vector3(-11,1.05f,-3.1f),"ORDERS");
      Prop("metal_office_desk",new Vector3(-11,0,-6.6f),new Vector3(2.2f,.85f,.85f));Point(Station.Supply,new Vector3(-11,1.05f,-6),"SUPPLIER");
      Prop("worn_metal_rack",new Vector3(-12,0,-10.5f),new Vector3(3.2f,2.2f,.8f));Point(Station.Shelf,new Vector3(-12,1.1f,-9.95f),"STOCK / PICK");
      stockVisual=new GameObject("Stock display").transform;stockVisual.position=new Vector3(-13,.65f,-10.4f);stockVisual.SetParent(root.transform);
      Prop("metal_office_desk",new Vector3(-4,0,-10),new Vector3(2.8f,.88f,.9f));Point(Station.Packing,new Vector3(-4,1.1f,-9.4f),"PACK");
      packVisual=new GameObject("Packing display").transform;packVisual.position=new Vector3(-4,.88f,-10);
      Prop("metal_office_desk",new Vector3(-2,0,-5.3f),new Vector3(1.7f,.85f,.8f));Point(Station.Invoice,new Vector3(-2,1.05f,-4.65f),"BILL");
      Prop("classic_laptop",new Vector3(-2,.85f,-5.3f),new Vector3(.5f,.35f,.4f));
      Prop("plastic_crate_01",new Vector3(-12,0,1.7f),new Vector3(.75f,.45f,.55f));Point(Station.Receiving,new Vector3(-12,.8f,1.7f),"RECEIVING");
      Prop("industrial_storage_cart",new Vector3(-2,0,1.7f),new Vector3(.9f,1,.6f));Point(Station.Courier,new Vector3(-2,1,.95f),"COURIER");
      Prop("potted_plant_01",new Vector3(-4,0,-.1f),new Vector3(.55f,1,.55f));
      for(int j=0;j<3;j++){var p=doorstep[j];House(p,j);}
      for(int i=0;i<4;i++){House(new Vector3(-39+i*9,0,33),3+i);}
      var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.93f,.82f);sun.intensity=1.45f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(48,-34,0);
      RenderSettings.ambientLight=new Color(.56f,.61f,.69f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.67f,.76f,.82f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=48;RenderSettings.fogEndDistance=105;
      for(int i=0;i<3;i++){var l=new GameObject("Workshop overhead").AddComponent<Light>();l.type=LightType.Point;l.intensity=3.5f;l.range=8;l.color=new Color(1,.94f,.83f);l.transform.position=new Vector3(-11+4*i,3.3f,-7);Prop("hanging_industrial_lamp",new Vector3(-11+4*i,3,-7),new Vector3(.5f,.4f,.5f));}
      BuildVehicle();
      var go=new GameObject("Founder");player=go.AddComponent<CharacterController>();player.height=1.8f;player.radius=.32f;player.center=new Vector3(0,.9f,0);player.stepOffset=.3f;go.transform.position=new Vector3(-7,.2f,-3.5f);
      cam=new GameObject("Player camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.SetParent(go.transform);cam.transform.localPosition=new Vector3(0,1.63f,0);cam.fieldOfView=74;cam.nearClipPlane=.05f;cam.farClipPlane=120;cam.gameObject.AddComponent<AudioListener>();
      hand=new GameObject("Carry anchor").transform;hand.SetParent(cam.transform,false);hand.localPosition=new Vector3(.36f,-.37f,.85f);var ambience=cam.gameObject.AddComponent<AudioSource>();ambience.clip=Resources.Load<AudioClip>("Audio/city");ambience.loop=true;ambience.volume=.16f;ambience.Play();
      SetCustomer();
    }
    Material Mat(string name,Color c,string texture,float smooth){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));m.name=name;m.color=c;m.SetFloat("_Smoothness",smooth);if(texture!=null){var t=Resources.Load<Texture2D>("Textures/"+texture);if(t)m.mainTexture=t;var n=Resources.Load<Texture2D>("Textures/"+texture+"-normal");if(n){m.SetTexture("_BumpMap",n);m.EnableKeyword("_NORMALMAP");} }return m;}
    GameObject Box(string n,Vector3 p,Vector3 scale,Material mat,bool collider=true,Transform parent=null){var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.name=n;b.transform.SetParent(parent?parent:root.transform);b.transform.position=p;b.transform.localScale=scale;b.GetComponent<MeshRenderer>().sharedMaterial=mat;if(!collider)Destroy(b.GetComponent<Collider>());return b;}
    GameObject Prop(string name,Vector3 p,Vector3 size,Transform parent=null){
      var prefab=Resources.Load<GameObject>("Models/"+name);
      if(!prefab)return Box(name,p+Vector3.up*size.y*.5f,size,steel,false,parent);
      var holder=new GameObject(name);holder.transform.SetParent(parent?parent:root.transform);holder.transform.position=p;
      var child=Instantiate(prefab,holder.transform);var rs=child.GetComponentsInChildren<Renderer>();if(rs.Length==0)return holder;
      var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
      var s=bounds.size;float factor=Mathf.Min(size.x/Mathf.Max(s.x,.001f),size.y/Mathf.Max(s.y,.001f),size.z/Mathf.Max(s.z,.001f));child.transform.localScale*=factor;
      bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);child.transform.position+=p-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
      foreach(var c in child.GetComponentsInChildren<Collider>())Destroy(c);
      if(parent==null&&(name=="metal_office_desk"||name=="worn_metal_rack"||name=="industrial_storage_cart"||name=="street_lamp_01"||name=="tree_small_02")){var c=holder.AddComponent<BoxCollider>();c.center=holder.transform.InverseTransformPoint(bounds.center);c.size=bounds.size;if(name=="tree_small_02")c.size=new Vector3(.3f,Mathf.Min(2,bounds.size.y),.3f);}
      return holder;
    }
    void Label(string text,Vector3 p,Quaternion rot,float size){var label=new GameObject(text).AddComponent<TextMesh>();label.transform.SetParent(root.transform);label.transform.position=p;label.transform.rotation=rot*Quaternion.Euler(0,180,0);label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.characterSize=size;label.fontSize=48;label.color=Color.white;}
    void Point(Station s,Vector3 p,string text){points[s]=p;var go=new GameObject(text);go.transform.SetParent(root.transform);go.transform.position=p;var col=go.AddComponent<SphereCollider>();col.radius=.65f;col.isTrigger=true;go.AddComponent<Interaction>().type=s;Label(text,p+Vector3.up*.78f,Quaternion.identity,.115f);}
    void House(Vector3 p,int index){
      Box("Front garden",p+new Vector3(0,.04f,3.6f),new Vector3(8,.14f,10),plaster);
      Box("Townhouse",p+new Vector3(0,2.6f,5),new Vector3(7.5f,5.2f,6),index%2==0?brick:plaster);
      Box("Roof trim",p+new Vector3(0,5.25f,5),new Vector3(8,.35f,6.5f),steel);
      Box("Door",p+new Vector3(0,1.15f,1.93f),new Vector3(1.35f,2.3f,.15f),wood);
      for(int x=-1;x<=1;x+=2)for(int y=0;y<2;y++){Box("Window frame",p+new Vector3(x*2,1.3f+y*2.3f,1.86f),new Vector3(1.6f,1.45f,.18f),white);Box("Glazing",p+new Vector3(x*2,1.3f+y*2.3f,1.75f),new Vector3(1.4f,1.25f,.08f),glass,false);}
      Prop("potted_plant_01",p+new Vector3(1.3f,0,1.25f),new Vector3(.65f,.9f,.65f));
      if(index<3)Label(customers[index],p+new Vector3(0,2.65f,1.75f),Quaternion.identity,.16f);
    }
    void BuildVehicle(){
      var v=new GameObject("Cargo van");vehicle=v.transform;vehicle.position=new Vector3(-5,0.2f,4.65f);vehicle.rotation=Quaternion.Euler(0,90,0);
      var rb=v.AddComponent<Rigidbody>();rb.mass=1250;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
      var col=v.AddComponent<BoxCollider>();col.center=new Vector3(0,.8f,0);col.size=new Vector3(1.8f,1.5f,3.8f);
      Box("Body",vehicle.position+Vector3.up*.7f,new Vector3(1.8f,1,3.8f),steel,false,vehicle).transform.rotation=vehicle.rotation;
      Box("Cab",vehicle.position+vehicle.TransformDirection(new Vector3(0,1.48f,.95f)),new Vector3(1.75f,1.15f,1.7f),white,false,vehicle).transform.rotation=vehicle.rotation;
      Box("Windshield",vehicle.position+vehicle.TransformDirection(new Vector3(0,1.55f,1.82f)),new Vector3(1.56f,.62f,.05f),glass,false,vehicle).transform.rotation=vehicle.rotation;
      Box("Cargo",vehicle.position+vehicle.TransformDirection(new Vector3(0,1.45f,-.9f)),new Vector3(1.78f,1.2f,1.86f),white,false,vehicle).transform.rotation=vehicle.rotation;
      motor=v.AddComponent<DeliveryMotor>();motor.body=rb;motor.wheels=new Transform[4];int i=0;
      foreach(float x in new[]{-.93f,.93f})foreach(float z in new[]{-1.23f,1.23f}){var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(wheel.GetComponent<Collider>());wheel.transform.SetParent(vehicle,false);wheel.transform.localPosition=new Vector3(x,.3f,z);wheel.transform.localRotation=Quaternion.Euler(0,0,90);wheel.transform.localScale=new Vector3(.68f,.15f,.68f);wheel.GetComponent<MeshRenderer>().sharedMaterial=black;motor.wheels[i++]=wheel.transform;}
      var anchor=new GameObject("Van interaction");anchor.transform.SetParent(vehicle,false);anchor.transform.localPosition=new Vector3(0,1,0);var t=anchor.AddComponent<SphereCollider>();t.radius=2.15f;t.isTrigger=true;anchor.AddComponent<Interaction>().type=Station.Van;
    }
    void SetCustomer(){if(customer)Destroy(customer.gameObject);if(door)Destroy(door.gameObject);int index=ledger.phase==Phase.Complete?Mathf.Max(0,ledger.completed-1)%3:ledger.completed%3;var p=doorstep[index];customer=Prop("resident-"+(index+1),p+new Vector3(1,0,.94f),new Vector3(.85f,1.68f,.7f)).transform;customer.rotation=Quaternion.Euler(0,180,0);var animator=customer.GetComponentInChildren<Animator>();var controller=Resources.Load<RuntimeAnimatorController>("Animations/resident-"+(index+1));if(animator&&controller){animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;}
      door=new GameObject("Customer handover").transform;door.position=p+new Vector3(0,1.1f,.8f);var c=door.gameObject.AddComponent<SphereCollider>();c.radius=.85f;c.isTrigger=true;door.gameObject.AddComponent<Interaction>().type=Station.Doorstep;
    }
    void Update(){
      if(paused){if(started&&Input.GetKeyDown(KeyCode.Escape))Resume();return;}if(!started)return;
      if(Input.GetKeyDown(KeyCode.Escape)){Pause();return;}
      if(Input.GetKeyDown(KeyCode.F5))Save();
      autosave+=Time.unscaledDeltaTime;if(autosave>=900){Save();autosave=0;}
      float mx=touchMode?touchLook.x:Input.GetAxisRaw("Mouse X")*sensitivity;
      float my=touchMode?touchLook.y:Input.GetAxisRaw("Mouse Y")*sensitivity;touchLook=Vector2.zero;
      float x=touchMode?touchMove.x:((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0)),z=touchMode?touchMove.y:((Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
      if(driving){if(vehicle.position.y<-4||Mathf.Abs(vehicle.position.x)>49||vehicle.position.z>65||vehicle.position.z<-31){motor.body.linearVelocity=Vector3.zero;vehicle.SetPositionAndRotation(new Vector3(-5,.2f,4.65f),Quaternion.Euler(0,90,0));Notify("Vehicle recovered to the workshop.");}motor.steer=x;motor.throttle=z;motor.brake=touchBrake||Input.GetKey(KeyCode.Space);var pivot=vehicle.position+Vector3.up*2.05f;var desiredCam=vehicle.TransformPoint(new Vector3(0,3.1f,-5.4f));var ray=desiredCam-pivot;float nearest=ray.magnitude;foreach(var hit in Physics.SphereCastAll(pivot,.23f,ray.normalized,ray.magnitude,~0,QueryTriggerInteraction.Ignore)){if(!hit.collider.transform.IsChildOf(vehicle)&&hit.collider.transform!=vehicle&&hit.distance<nearest){nearest=hit.distance;desiredCam=pivot+ray.normalized*Mathf.Max(.3f,hit.distance-.3f);}}cam.transform.position=Vector3.Lerp(cam.transform.position,desiredCam,1-Mathf.Exp(-12*Time.deltaTime));cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(vehicle.position+Vector3.up*1.1f-cam.transform.position),1-Mathf.Exp(-9*Time.deltaTime));if(Input.GetKeyDown(KeyCode.F))Interact(Station.Van);}
      else{
        yaw+=mx;pitch=Mathf.Clamp(pitch-my,-78,78);player.transform.rotation=Quaternion.Euler(0,yaw,0);cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
        var desired=player.transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(x,0,z),1))*(Input.GetKey(KeyCode.LeftShift)?5.4f:3.5f);
        velocity=Vector3.MoveTowards(velocity,desired,19*Time.deltaTime);vertical=player.isGrounded?-.8f:vertical-18*Time.deltaTime;player.Move((velocity+Vector3.up*vertical)*Time.deltaTime);
        if(player.transform.position.y<-4){player.enabled=false;player.transform.position=new Vector3(-7,.2f,-3.5f);player.enabled=true;}
        if(Input.GetKeyDown(KeyCode.E))Use();
      }
      if(ledger.Tick(Time.deltaTime)){Complete(false);return;}
      if(ledger.phase==Phase.Receive&&readyAt>0&&Time.unscaledTime>=readyAt){readyAt=0;Notify("Supplier delivery is ready at the receiving bay.");}
      UpdateHUD();
    }
    readonly RaycastHit[] targetHits=new RaycastHit[24];
    static readonly System.Collections.Generic.IComparer<RaycastHit> hitComparer=System.Collections.Generic.Comparer<RaycastHit>.Create((a,b)=>a.distance.CompareTo(b.distance));
    Interaction Target(){
      if(driving)return null;
      // Raycast all, ignore player and allow trigger only before real obstructions.
      int n=Physics.RaycastNonAlloc(cam.transform.position,cam.transform.forward,targetHits,3.2f,~0,QueryTriggerInteraction.Collide);Array.Sort(targetHits,0,n,hitComparer);
      for(int i=0;i<n;i++){var h=targetHits[i];if(h.collider.transform==player.transform||h.collider.transform.IsChildOf(player.transform))continue;var point=h.collider.GetComponent<Interaction>();if(point)return point;if(!h.collider.isTrigger)return null;}
      return null;
    }
    public void Use(){if(driving){Interact(Station.Van);return;}var t=Target();if(t)Interact(t.type);else Notify("Aim at a nearby workstation or customer.");}
    void Interact(Station s){
      if(!started||paused)return;
      bool changed=false;
      switch(s){
        case Station.Terminal:if(ledger.phase==Phase.Choose||ledger.phase==Phase.Complete){Offer();return;}Notify("Order "+ledger.sku+" · "+ledger.units+" units");break;
        case Station.Supply:if(ledger.Purchase(Selected)){readyAt=Time.unscaledTime+8;changed=true;Notify("Purchase placed. Receiving bay in 8 seconds.");}break;
        case Station.Receiving:if(ledger.phase==Phase.Receive&&readyAt==0&&!supplyCarried){changed=ledger.Receive();supplyCarried=changed;Carry("plastic_crate_01",new Vector3(.52f,.34f,.38f));}break;
        case Station.Shelf:
          if(ledger.phase==Phase.Stock && supplyCarried){changed=ledger.StockOne();if(ledger.phase==Phase.Pick){supplyCarried=false;ClearCarry();}}
          else if(ledger.phase==Phase.Pick&&!itemCarried){changed=ledger.PickOne();itemCarried=changed;if(changed)CarryProduct();}
          break;
        case Station.Packing:
          if(itemCarried){itemCarried=false;changed=ledger.PlacePicked();ClearCarry();Box("Picked item",packVisual.position+new Vector3((ledger.picked%3)*.2f, .12f,0),new Vector3(.18f,.23f,.18f),cardboard,false,packVisual);}
          else if(ledger.Pack()){changed=true;for(int i=packVisual.childCount-1;i>=0;i--)Destroy(packVisual.GetChild(i).gameObject);Carry("cardboard_box_01",new Vector3(.45f,.32f,.33f));parcelCarried=true;}
          break;
        case Station.Invoice:if(parcelCarried&&ledger.Bill()){changed=true;Notify("Invoice "+ledger.Money(ledger.invoice)+" · carton labelled.");}break;
        case Station.Courier:if(parcelCarried&&ledger.Courier(450)){parcelCarried=false;ClearCarry();changed=true;Notify("Courier collected parcel. Tracking: in transit.");}break;
        case Station.Van:
          if(driving){ExitVehicle();return;}
          if(parcelCarried && ledger.phase==Phase.Dispatch && ledger.Load()){parcelCarried=false;ClearCarry();changed=true;Notify("Parcel loaded. Interact again to drive.");}
          else if(ledger.phase==Phase.Deliver&&ledger.parcelLoaded){if(Vector3.Distance(vehicle.position,door.position)<10){ledger.Unload();parcelCarried=true;Carry("cardboard_box_01",new Vector3(.45f,.32f,.33f));changed=true;}else EnterVehicle();}
          else if(parcelCarried&&ledger.phase==Phase.Deliver&&ledger.Reload()){parcelCarried=false;ClearCarry();changed=true;}
          else EnterVehicle();break;
        case Station.Doorstep:if(parcelCarried&&ledger.Deliver()){var a=customer.GetComponentInChildren<Animator>();if(a&&a.runtimeAnimatorController)a.SetTrigger("Wave");parcelCarried=false;ClearCarry();changed=true;Complete(true);}else if(ledger.phase==Phase.Complete)Notify("Thank you for the delivery!");break;
      }
      if(changed){RefreshStock();Save(false);}else if(s!=Station.Terminal)Notify("Not ready for this step yet. Check the objective.");
    }
    void EnterVehicle(){if(parcelCarried||itemCarried||supplyCarried){Notify("Put your goods away before driving.");return;}driving=true;motor.occupied=true;player.enabled=false;cam.transform.SetParent(null,true);}
    void ExitVehicle(){
      var position=vehicle.position+vehicle.right*1.75f+Vector3.up*.15f;
      if(Physics.CheckCapsule(position+Vector3.up*.4f,position+Vector3.up*1.45f,.32f,~0,QueryTriggerInteraction.Ignore)){Notify("Park somewhere with space before exiting.");return;}
      if(motor.body.linearVelocity.magnitude>1.3f){Notify("Stop the vehicle before exiting.");return;}
      driving=false;motor.occupied=false;motor.throttle=0;motor.steer=0;motor.brake=true;player.transform.position=position;player.enabled=true;yaw=vehicle.eulerAngles.y;pitch=0;cam.transform.SetParent(player.transform,false);cam.transform.localPosition=new Vector3(0,1.63f,0);cam.transform.localRotation=Quaternion.identity;
    }
    void Carry(string model,Vector3 size){ClearCarry();held=Prop(model,hand.position,size,hand).transform;held.localRotation=Quaternion.identity;held.localPosition=Vector3.zero;}
    void CarryProduct(){
      ClearCarry();var shape=Selected.shape=="bottle"?PrimitiveType.Cylinder:PrimitiveType.Cube;
      var obj=GameObject.CreatePrimitive(shape);Destroy(obj.GetComponent<Collider>());obj.transform.SetParent(hand,false);
      obj.transform.localScale=shape==PrimitiveType.Cylinder?new Vector3(.12f,.15f,.12f):new Vector3(.17f,.23f,.11f);
      Color color; if(!ColorUtility.TryParseHtmlString(Selected.color,out color))color=Color.white;
      obj.GetComponent<MeshRenderer>().sharedMaterial=Mat(Selected.name,color,null,.35f);held=obj.transform;
      
    }
    void ClearCarry(){if(held)Destroy(held.gameObject);held=null;}
    void RefreshStock(){for(int i=stockVisual.childCount-1;i>=0;i--)Destroy(stockVisual.GetChild(i).gameObject);int count=Mathf.Min(ledger.inventory[ledger.productIndex],12);for(int i=0;i<count;i++)Box("Stock unit",stockVisual.position+new Vector3(.24f*(i%6),.12f+.52f*(i/6),0),new Vector3(.2f,.24f,.19f),cardboard,false,stockVisual);}
    void Save(bool announce=true){try{var file=SavePath;var temp=file+".tmp";var record=new SaveRecord{ledger=ledger,playerPosition=player.transform.position,vehiclePosition=vehicle.position,yaw=yaw,vehicleYaw=vehicle.eulerAngles.y,wasDriving=driving};File.WriteAllText(temp,JsonUtility.ToJson(record,true));if(File.Exists(file))File.Replace(temp,file,file+".bak");else File.Move(temp,file);if(announce)Notify("Saved in slot "+slot);}catch(Exception e){Notify("Save failed: "+e.Message);}}
    bool SafePosition(Vector3 p)=>!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&Mathf.Abs(p.x)<70&&Mathf.Abs(p.z)<90&&p.y>-5&&p.y<15;
    void Load(){try{if(!File.Exists(SavePath)){Notify("No save in this slot.");return;}var record=JsonUtility.FromJson<SaveRecord>(File.ReadAllText(SavePath));var candidate=record?.ledger;if(record==null||record.version!=1||candidate==null||!candidate.Valid()||candidate.productIndex>=catalog.products.Length||!SafePosition(record.playerPosition)||!SafePosition(record.vehiclePosition))throw new Exception("Invalid save");ledger=candidate;driving=false;motor.occupied=false;motor.throttle=0;motor.steer=0;motor.body.linearVelocity=Vector3.zero; motor.body.angularVelocity=Vector3.zero;player.enabled=false;vehicle.SetPositionAndRotation(record.vehiclePosition,Quaternion.Euler(0,record.vehicleYaw,0));player.transform.position=record.wasDriving?vehicle.position+vehicle.right*1.75f+Vector3.up*.15f:record.playerPosition;player.enabled=true;cam.transform.SetParent(player.transform,false);cam.transform.localPosition=new Vector3(0,1.63f,0);cam.transform.localRotation=Quaternion.identity;yaw=record.wasDriving?record.vehicleYaw:record.yaw;pitch=0;
      // Restore physical ownership deterministically at the current task.
      supplyCarried=ledger.phase==Phase.Stock;itemCarried=ledger.itemInHand;parcelCarried=ledger.phase==Phase.Invoice||ledger.phase==Phase.Dispatch||(ledger.phase==Phase.Deliver&&!ledger.parcelLoaded&&!ledger.courierInTransit);
      ClearCarry();if(itemCarried)CarryProduct();if(supplyCarried)Carry("plastic_crate_01",new Vector3(.52f,.34f,.38f));if(parcelCarried)Carry("cardboard_box_01",new Vector3(.45f,.32f,.33f));
      if(ledger.phase==Phase.Deliver&&ledger.parcelLoaded)Notify("Parcel is still in your van.");
      readyAt=0;SetCustomer();RefreshStock();for(int i=packVisual.childCount-1;i>=0;i--)Destroy(packVisual.GetChild(i).gameObject);if(ledger.phase==Phase.Pick||ledger.phase==Phase.Pack){int placed=ledger.picked-(ledger.itemInHand?1:0);for(int i=0;i<placed;i++)Box("Placed product",packVisual.position+new Vector3((i%3)*.2f,.12f,.22f*(i/3)),new Vector3(.18f,.23f,.18f),cardboard,false,packVisual);}Begin();}catch(Exception e){Notify("Cannot load: "+e.Message);}}
    string Objective(){
      switch(ledger.phase){
        case Phase.Choose:case Phase.Complete:return "Accept a new order at the laptop";
        case Phase.Supply:return "Buy "+ledger.supplierDue+" × "+Selected.name+" from supplier";
        case Phase.Receive:return readyAt>0?"Waiting for supplier · explore the workshop":"Collect the crate at the receiving bay";
        case Phase.Stock:return "Carry crate to shelf · stock "+ledger.stocked+"/"+ledger.supplierDue;
        case Phase.Pick:case Phase.Pack:
          if(itemCarried)return "Carry product to packing table";
          return ledger.phase==Phase.Pick?"Pick "+Selected.name+" · "+ledger.picked+"/"+ledger.units:"Seal the carton at the packing table";
        case Phase.Invoice:return "Take carton to billing desk";
        case Phase.Dispatch:return "Load the van or send via courier";
        case Phase.Deliver:if(ledger.parcelLoaded&&!driving&&Vector3.Distance(vehicle.position,door.position)<10)return "Collect parcel from the van";if(ledger.courierInTransit)return "Courier in transit · "+Mathf.Ceil(ledger.courierRemaining)+"s";return ledger.parcelLoaded?(driving?"Drive to ":"Enter van and drive to ")+ledger.customer+" · "+Mathf.Round(Vector3.Distance(vehicle.position,door.position))+" m":"Hand parcel to "+ledger.customer+" · "+Mathf.Round(Vector3.Distance(player.transform.position,door.position))+" m";
        default:return "";
      }
    }
    void UpdateHUD(){objective.text=Objective()+(ledger.contract=="Priority"&&ledger.phase!=Phase.Complete?"  •  bonus "+Mathf.Max(0,Mathf.CeilToInt(180-ledger.elapsed))+"s":"");UpdateDirection();cashText.text=ledger.Money(ledger.cash)+"  •  "+ledger.completed+" deliveries";
      var t=Target();hint.text=driving?Mathf.Round(motor.body.linearVelocity.magnitude*3.6f)+" km/h   •   F exit when stopped":t?(touchMode?"Tap USE  •  ":"E  •  ")+t.type.ToString():"";notification.gameObject.SetActive(Time.unscaledTime<noticeUntil);}
    void UpdateDirection(){
      if(ledger.courierInTransit){directionText.text="";return;}
      Vector3 p;Station station;
      switch(ledger.phase){
        case Phase.Choose:case Phase.Complete:station=Station.Terminal;break;
        case Phase.Supply:station=Station.Supply;break;
        case Phase.Receive:station=Station.Receiving;break;
        case Phase.Stock:station=Station.Shelf;break;
        case Phase.Pick:case Phase.Pack:station=itemCarried||ledger.phase==Phase.Pack?Station.Packing:Station.Shelf;break;
        case Phase.Invoice:station=Station.Invoice;break;
        case Phase.Dispatch:station=Station.Van;break;
        case Phase.Deliver:station=ledger.parcelLoaded&&!driving?Station.Van:Station.Doorstep;break;
        default:station=Station.Terminal;break;
      }
      if(station==Station.Van)p=vehicle.position;else if(station==Station.Doorstep)p=door.position;else if(!points.TryGetValue(station,out p)){directionText.text="";return;}
      Vector3 delta=p-(driving?vehicle.position:player.transform.position);delta.y=0;
      Vector3 forward=driving?vehicle.forward:player.transform.forward;
      float a=Vector3.SignedAngle(forward,delta,Vector3.up);
      string arrow=Mathf.Abs(a)<30?"↑":Mathf.Abs(a)>150?"↓":a>0?"→":"←";
      directionText.text=arrow+"  "+station+"  •  "+Mathf.RoundToInt(delta.magnitude)+" m";
    }
    void Notify(string s){if(!notification)return;notification.text=s;notification.gameObject.SetActive(true);noticeUntil=Time.unscaledTime+4;}
    void BuildUI(){
      var es=new GameObject("EventSystem");es.AddComponent<EventSystem>();es.AddComponent<StandaloneInputModule>();
      var ui=new GameObject("Interface");canvas=ui.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;ui.AddComponent<GraphicRaycaster>();
      var scaler=ui.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
      hud=Panel("HUD",canvas.transform,new Vector2(0,0),new Vector2(1,1),Vector2.zero,Vector2.zero,Color.clear);
      var ob=Panel("Objective",hud,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-108),new Vector2(425,-16),new Color(.035f,.06f,.08f,.86f));
      TextAt("FIRST SHIFT  /  FROM ZERO",ob,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-32),new Vector2(-10,-7),17,new Color(.9f,.73f,.46f));
      objective=TextAt("",ob,new Vector2(0,0),new Vector2(1,1),new Vector2(12,7),new Vector2(-12,-34),21,Color.white);
      directionText=TextAt("",hud,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-145),new Vector2(425,-110),19,Color.white);
      cashText=TextAt("",hud,new Vector2(1,1),new Vector2(1,1),new Vector2(-305,-58),new Vector2(-105,-12),22,Color.white);cashText.alignment=TextAnchor.MiddleRight;
      ButtonAt("MENU",hud,new Vector2(1,1),new Vector2(1,1),new Vector2(-99,-60),new Vector2(-16,-12),Pause);
      hint=TextAt("",hud,new Vector2(1,0),new Vector2(1,0),new Vector2(-435,82),new Vector2(-18,138),20,Color.white);hint.alignment=TextAnchor.MiddleRight;
      notification=TextAt("",hud,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-340,18),new Vector2(340,74),20,Color.white);notification.alignment=TextAnchor.MiddleCenter;
      var dot=TextAt("·",hud,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-15,-15),new Vector2(15,15),29,Color.white);dot.alignment=TextAnchor.MiddleCenter;
      mobile=Panel("Touch controls",hud,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear);mobile.gameObject.SetActive(touchMode);
      var pad=Panel("Move pad",mobile,Vector2.zero,Vector2.zero,new Vector2(22,22),new Vector2(202,202),new Color(.06f,.09f,.12f,.48f));var padText=TextAt("↑\n←     →\n↓",pad,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,30,Color.white);padText.alignment=TextAnchor.MiddleCenter;
      var drag=pad.gameObject.AddComponent<TouchArea>();drag.onDrag=(e)=>{RectTransformUtility.ScreenPointToLocalPointInRectangle(pad,e.position,e.pressEventCamera,out var p);touchMove=Vector2.ClampMagnitude(p/75,1);};drag.onEnd=()=>touchMove=Vector2.zero;
      var look=Panel("Look area",mobile,new Vector2(.5f,.2f),new Vector2(1,.86f),Vector2.zero,Vector2.zero,new Color(0,0,0,.001f));var ld=look.gameObject.AddComponent<TouchArea>();ld.onDrag=e=>touchLook+=e.delta*.11f*sensitivity;ld.onEnd=()=>touchLook=Vector2.zero;
      ButtonAt("USE / EXIT",mobile,new Vector2(1,0),new Vector2(1,0),new Vector2(-160,18),new Vector2(-15,78),Use);
      var brake=ButtonAt("BRAKE",mobile,new Vector2(1,0),new Vector2(1,0),new Vector2(-160,84),new Vector2(-15,135),()=>{});var bd=brake.gameObject.AddComponent<TouchArea>();bd.onDrag=e=>touchBrake=true;bd.onEnd=()=>touchBrake=false;
      menu=Panel("Menu",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.025f,.04f,.055f,.94f));
    }
    RectTransform Panel(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,Color color){var g=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=offMin;r.offsetMax=offMax;var im=g.GetComponent<Image>();im.color=color;im.raycastTarget=color.a>0;return r;}
    Text TextAt(string value,Transform parent,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,int size,Color c){var g=new GameObject("Text",typeof(RectTransform),typeof(Text));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=offMin;r.offsetMax=offMax;var t=g.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;t.fontSize=size;t.color=c;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;}
    Button ButtonAt(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,Action action){var r=Panel(name,parent,min,max,offMin,offMax,new Color(.19f,.28f,.32f));var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(()=>action());var t=TextAt(name,r,Vector2.zero,Vector2.one,new Vector2(8,0),new Vector2(-8,0),19,Color.white);t.alignment=TextAnchor.MiddleCenter;return b;}
    void ResetMenu(string header,string subtitle){
      if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
      for(int i=menu.childCount-1;i>=0;i--){var child=menu.GetChild(i).gameObject;child.SetActive(false);Destroy(child);}
      menu.gameObject.SetActive(true);hud.gameObject.SetActive(false);paused=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;if(motor){motor.throttle=0;motor.steer=0;motor.brake=true;}
      TextAt(header,menu,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-420,-120),new Vector2(420,-44),48,new Color(.93f,.79f,.53f)).alignment=TextAnchor.MiddleCenter;
      TextAt(subtitle,menu,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-440,-180),new Vector2(440,-116),21,Color.white).alignment=TextAnchor.MiddleCenter;
    }
    void MenuButton(string label,int row,Action action){ButtonAt(label,menu,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-230,96-row*66),new Vector2(230,148-row*66),action);}
    void ShowTitle(){ResetMenu("FROM ZERO","BUSINESS EMPIRE  •  UNITY FIRST SHIFT");MenuButton("NEW GAME",0,()=>{if(File.Exists(SavePath)){ConfirmNew();return;}Begin();});MenuButton("CONTINUE  /  SLOT "+slot,1,Load);MenuButton("SAVE SLOTS",2,Slots);MenuButton("SETTINGS",3,Settings);MenuButton("QUIT",4,Application.Quit);}
    void ConfirmNew(){ResetMenu("START OVER?","The existing slot will be overwritten when you make progress.");MenuButton("START NEW GAME",0,()=>{ledger=new OrderLedger();ClearCarry();supplyCarried=itemCarried=parcelCarried=false;SetCustomer();RefreshStock();Begin();});MenuButton("BACK",1,ShowTitle);}
    void Begin(){started=true;Resume();Notify("WASD / mouse · E interact · Esc menu · F5 save");}
    void Resume(){paused=false;Time.timeScale=1;menu.gameObject.SetActive(false);hud.gameObject.SetActive(true);Cursor.lockState=touchMode?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=touchMode;touchMove=touchLook=Vector2.zero;touchBrake=false;}
    public void Pause(){if(paused||!started)return;ResetMenu("PAUSED","Your business is waiting.");MenuButton("RESUME",0,Resume);MenuButton("SAVE",1,()=>{Save(false);Resume();Notify("Saved in slot "+slot);});MenuButton("SETTINGS",2,Settings);MenuButton("SAVE SLOTS",3,Slots);MenuButton("QUIT",4,Application.Quit);}
    void Slots(){ResetMenu("SAVE PROFILES","Select one of 10 independent slots. Continue loads the selected slot.");
      for(int i=1;i<=10;i++){int n=i;float x=-290+((i-1)%5)*120,y=128-((i-1)/5)*65;var save=Path.Combine(Application.persistentDataPath,"fromzero-unity-slot-"+n+".json");ButtonAt((slot==n?"• ":"")+n+(File.Exists(save)?" Saved":" Empty"),menu,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(x,y),new Vector2(x+112,y+48),()=>{slot=n;Slots();});}
      MenuButton("LOAD SLOT "+slot,2,Load);MenuButton("DELETE SLOT "+slot,3,()=>{ResetMenu("DELETE SAVE?","Delete only the selected slot and backup.");MenuButton("CONFIRM DELETE",0,()=>{foreach(string suffix in new[]{"",".bak",".tmp"})if(File.Exists(SavePath+suffix))File.Delete(SavePath+suffix);Slots();});MenuButton("CANCEL",1,Slots);});MenuButton("BACK",4,BackMenu);}
    void BackMenu(){if(started){paused=false;Pause();}else ShowTitle();}
    void Settings(){ResetMenu("SETTINGS","Graphics, sensitivity and sound. Quality targets are provisional.");MenuButton("GRAPHICS: PERFORMANCE",0,()=>{ApplyQuality(false);Settings();});MenuButton("GRAPHICS: QUALITY",1,()=>{ApplyQuality(true);Settings();});MenuButton("SENSITIVITY: "+sensitivity.ToString("0.0"),2,()=>{sensitivity=sensitivity>=2.5f?.8f:sensitivity+.3f;PlayerPrefs.SetFloat("lookSensitivity",sensitivity);PlayerPrefs.Save();Settings();});MenuButton("VOLUME: "+Mathf.Round(AudioListener.volume*100)+"%",3,()=>{AudioListener.volume=AudioListener.volume<.1f?1:Mathf.Max(0,AudioListener.volume-.25f);PlayerPrefs.SetFloat("masterVolume",AudioListener.volume);PlayerPrefs.Save();Settings();});MenuButton("BACK",4,BackMenu);}
    void ApplyQuality(bool high){QualitySettings.shadowDistance=high?65:20;Application.targetFrameRate=high?60:30;SetRenderScale(high?1:.7f);PlayerPrefs.SetInt("qualityPreset",high?1:0);PlayerPrefs.Save();}
    void SetRenderScale(float scale){if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp){urp.renderScale=scale;urp.shadowDistance=scale<.85f?20:65;urp.msaaSampleCount=scale<.85f?1:2;}}
    void Offer(){int index=ledger.completed%3;int p=ledger.completed%catalog.products.Length;var product=catalog.products[p];int quantity=ledger.completed==0?2:3+(ledger.completed%2);
      ResetMenu("ORDER DESK",customers[index]+"  •  "+product.name+" × "+quantity+"  •  "+ledger.Money(quantity*ledger.Cents(product.price)));
      MenuButton("STANDARD  /  PERSONAL DELIVERY",0,()=>Accept(product,p,quantity,index,false));MenuButton("PRIORITY  /  +$4 IF WITHIN 3 MIN",1,()=>Accept(product,p,quantity,index,true));MenuButton("DECLINE",2,Resume);
    }
    void Accept(Product p,int index,int quantity,int person,bool express){if(!ledger.Accept(p,index,quantity,customers[person],express)){Resume();Notify("Not enough working capital.");return;}SetCustomer();Resume();RefreshStock();Save(false);}
    void Complete(bool personal){
      ResetMenu("DELIVERY COMPLETE",ledger.customer+"  •  "+ledger.Money(ledger.invoice+ledger.reward)+" received  •  Margin "+ledger.Money(ledger.Profit));
      if(personal){var tex=Resources.Load<Texture2D>("Portraits/resident-"+((ledger.completed-1)%3+1));
        if(tex){var box=Panel("Customer portrait",menu,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(30,-190),new Vector2(270,145),Color.white);var im=box.GetComponent<Image>();im.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f));im.preserveAspect=true;}
        TextAt(lines[(ledger.completed-1)%3],menu,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-230,40),new Vector2(230,130),22,Color.white);
        MenuButton("THANK YOU. SEE YOU AGAIN.",2,Resume);
      }else MenuButton("BACK TO BUSINESS",2,Resume);
      Save(false);
    }
    void OnApplicationPause(bool p){if(p&&started)Save(false);}
 }
 public sealed class TouchArea:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler{
    public Action<PointerEventData> onDrag;public Action onEnd;
    public void OnPointerDown(PointerEventData e)=>onDrag?.Invoke(e);
    public void OnDrag(PointerEventData e)=>onDrag?.Invoke(e);
    public void OnPointerUp(PointerEventData e)=>onEnd?.Invoke();
 }
}
