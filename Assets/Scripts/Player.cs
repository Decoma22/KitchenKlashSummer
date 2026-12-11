using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    //TO-DO: Get rid of Cruft
    //you can SerializeField to allow something to be modifiable in editor but not public
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] public Transform holdPoint;
    public Ingredients HeldIngredient {  get; private set; }
    private CameraSwitch cameraSwitch;
    private Rigidbody rb;
    private Vector3 moveDir;

    private void Start()
    {
        cameraSwitch = FindAnyObjectByType<CameraSwitch>();
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (cameraSwitch.IsUsingWorkstationCamera == false)
        {
            Evaluate_Movement();
        }
        else
        {
            moveDir = Vector3.zero;
        }
        
    }

    private void FixedUpdate()
    {
        Vector3 targetVelocity = moveDir * moveSpeed;
        targetVelocity.y = rb.velocity.y;
        rb.velocity = targetVelocity;
        rb.angularVelocity = Vector3.zero;
    }

    private void Evaluate_Movement()
        {
        Vector2 inputVector = new Vector2(0, 0);
        if (Input.GetKey(KeyCode.W))
        {
            inputVector.y = +1;
        }
        if (Input.GetKey(KeyCode.A))
        {
            inputVector.x = -1;
        }
        if (Input.GetKey(KeyCode.S))
        {
            inputVector.y = -1;
        }
        if (Input.GetKey(KeyCode.D))
        {
            inputVector.x = +1;
        }
        inputVector = inputVector.normalized;
        moveDir = new Vector3(inputVector.x, 0f, inputVector.y);
        float rotateSpeed = 15f;
        if (moveDir != Vector3.zero)
        {
            transform.forward = Vector3.Slerp(
                transform.forward,
                moveDir,
                Time.deltaTime * rotateSpeed
            );
        }
        // Debug.Log(inputVector);



    }

    public void Snap_Movement(Transform snapPoint)
    {
        transform.position = snapPoint.position;
    }

    public bool SetHeldIngredient(Ingredients ingredient)
    {
        if (ingredient == null) return false;
        if (HeldIngredient != null && HeldIngredient != ingredient) return false;
        HeldIngredient = ingredient;
        return true;
    }

    public void ClearHeldIngredient(Ingredients ingredient)
    {
        if (HeldIngredient == ingredient)
        {
            HeldIngredient = null;
            //DEBUG print("clearheldran");
        }
    }
}
