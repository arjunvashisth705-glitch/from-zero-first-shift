using UnityEngine;
namespace FromZero {
    // Arcade cargo vehicle: forces at a fixed timestep, friction and physical world collisions.
    public sealed class DeliveryMotor : MonoBehaviour {
        public Rigidbody body; public Transform[] wheels; public bool occupied; public float throttle,steer; public bool brake;
        void FixedUpdate(){
            if(!occupied){body.linearDamping=5f;return;}
            body.linearDamping=brake?5.5f:.55f;
            float speed=Vector3.Dot(body.linearVelocity,transform.forward);
            if(Mathf.Abs(speed)<12f || Mathf.Sign(speed)!=Mathf.Sign(throttle))body.AddForce(transform.forward*throttle*5f,ForceMode.Acceleration);
            Vector3 sideways=transform.right*Vector3.Dot(body.linearVelocity,transform.right);
            body.AddForce(-sideways*5f,ForceMode.Acceleration);
            float direction=Mathf.Abs(speed)<.25f?0:Mathf.Sign(speed);
            body.MoveRotation(body.rotation*Quaternion.Euler(0,steer*direction*Mathf.Clamp(Mathf.Abs(speed)*10f,0,72)*Time.fixedDeltaTime,0));
        }
        void Update(){if(wheels==null)return;float speed=Vector3.Dot(body.linearVelocity,transform.forward);foreach(var wheel in wheels)wheel.Rotate(Vector3.right,speed*Time.deltaTime*150f,Space.Self);}
    }
}
