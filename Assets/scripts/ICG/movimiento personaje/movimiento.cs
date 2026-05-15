using UnityEngine;

public class movimiento : MonoBehaviour
{
    
    Vector3 posicion, rotacion;
    public float speed = 10f;

    bool isMoving = false;
    float MovX = 0f, MovY = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
       
        print(transform.position);
        //posicion = transform.position;
        

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            isMoving = true;
            //MovX = -1f;
            posicion = Vector3.left;
            rotacion = new Vector3(0,0,10f);
        }
        else if (Input.GetKeyUp(KeyCode.LeftArrow))
        {
            isMoving = false;
            //MovX = 0f;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            isMoving = true;
           // MovX = 1f;
           posicion = Vector3.right;
           rotacion = new Vector3(0,0,-10f);
        }
        else if (Input.GetKeyUp(KeyCode.RightArrow))
        {
            isMoving = false;
            //MovX = 0f;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            isMoving = true;
           // MovY = 1f;
           posicion = Vector3.up;
           rotacion = new Vector3(0,0,-10f);
        }
        else if (Input.GetKeyUp(KeyCode.UpArrow))
        {
            isMoving = false;
            //MovY = 0f;
           
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            isMoving = true;
            //MovY = -1f;
            posicion = Vector3.down;
            rotacion = new Vector3(0,0,10f);
        }
        else if (Input.GetKeyUp(KeyCode.DownArrow))
        {
            isMoving = false;
            //MovY = 0f;
        }


        //posicion = new Vector3(transform.position.x + MovX*speed*Time.deltaTime, transform.position.y + MovY*speed*Time.deltaTime,0);
        //if(isMoving) transform.position = posicion;

        /*float horizontal = 0f;
        if (Input.GetKey(KeyCode.A)) horizontal -= 1f;
        if (Input.GetKey(KeyCode.D)) horizontal += 1f;*/

        if(isMoving){
                transform.Translate(posicion * Time.deltaTime*speed, Space.World);
               transform.Rotate(rotacion,Space.Self);

        } 
    }

    void OnCollisionEnter2D(Collision2D coll) {
        if (coll.gameObject.tag == "Enemy")
            Destroy(coll.gameObject);
        
    }
}
