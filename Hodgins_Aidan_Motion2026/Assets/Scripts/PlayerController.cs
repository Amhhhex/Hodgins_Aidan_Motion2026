using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{

    public float apexHeight;
    public float apexTime;


    public float gravity;
    float initialJumpVelocity;

    public float terminalVelocity;


    private bool wasJumpTriggered = false;


    public enum FacingDirection
    {
        left, right
    }

    public enum MoveState
    {
        idle, move, walk, jump
    }
    private MoveState currentMoveState = MoveState.idle;

    private bool isDashing = false;


    public Rigidbody2D playerRB;

    public float accelerationTime;
    public float decelerationTime;
    public float maxSpeed;

    public float groundCheckDistance;

    public LayerMask groundMask;

    private float acceleration;
    private float deceleration;

    //This is storing the last direction that the character has been facing
    private FacingDirection lastFacingDirection = FacingDirection.right;
    private Vector2 playerInput;

    public float dashSpeed;

    public float dashDuration;

    private float timeDashing = 0f;
    private bool dashTriggered = false;

    public float coyoteThreshold;

    public float currentCoyoteTime;

    bool airDashTriggered = false;

    public float airDashSpeed;

    public SpriteRenderer zeroGZone;

    Vector2 storedVelocity;

    public float climbSpeed;

    public float climbSpeedThreshold;

    public float climbRaycastOffset;

    // Start is called before the first frame update
    void Start()
    {
        gravity = -2 * apexHeight / (apexTime * apexTime);
        initialJumpVelocity = 2 * apexHeight / apexTime;


        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;
    }

    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
        

        
        if(!airDashTriggered && !zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
        {
            MovementUpdate(playerInput);
        }
        
    }


    // Update is called once per frame
    void Update()
    {

        if(!IsGrounded())
        {
            currentCoyoteTime += Time.deltaTime;
        }

        else
        {
            currentCoyoteTime = 0f;
        }

        if(IsTouchingWall() && (Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed))
        {
            Vector2 currentVelocity = playerRB.linearVelocity;

            currentVelocity.y += climbSpeed * Time.deltaTime;

            if(currentVelocity.y > climbSpeedThreshold)
            {
                currentVelocity.y = climbSpeedThreshold;
            }

            playerRB.linearVelocity = currentVelocity;
        }

        playerInput = new Vector2();
        if (Keyboard.current.aKey.isPressed)
        {
            playerInput.x -= 1f;
        }
        if (Keyboard.current.dKey.isPressed)
        {
            playerInput.x += 1f;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            dashTriggered = true;
            isDashing = true;
        }

        if (Keyboard.current.wKey.wasPressedThisFrame && currentCoyoteTime < coyoteThreshold)
        {
            wasJumpTriggered = true;
        }
        
        if(Keyboard.current.eKey.wasPressedThisFrame)
        {
            storedVelocity = playerRB.linearVelocity;

            gravity = 0;
            Vector2 currentVelocity = playerRB.linearVelocity;


            currentVelocity.x = 0f;
            currentVelocity.y = 0f;

            playerRB.linearVelocity = currentVelocity;
        }
        

        if(Keyboard.current.eKey.isPressed)
        {
            airDashTriggered = true;

            Vector3 worldMousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            worldMousePosition.z = 0f;

            Debug.DrawLine(transform.position, worldMousePosition, Color.red);
        }

        if(Keyboard.current.eKey.wasReleasedThisFrame)
        {
            gravity = -2 * apexHeight / (apexTime * apexTime);

            airDashTriggered = false;

            //playerRB.linearVelocity = storedVelocity;

            playerRB.linearVelocity += MouseVector();




        }

    }


    private Vector2 MouseVector()
    {
        Vector3 worldMousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        worldMousePosition.z = 0f;

        Vector2 vectorToMouse = worldMousePosition - transform.position;

        vectorToMouse = vectorToMouse.normalized;

        vectorToMouse *= airDashSpeed;

        return vectorToMouse;

    }

    private void MovementUpdate(Vector2 playerInput)
    {
        Vector2 currentVelocity = playerRB.linearVelocity;

        //If we are not dashing, then apply input related stuff as normal (for horizontal motion)
        if (!isDashing)
        {
            currentVelocity = WalkUpdate(playerInput, currentVelocity);
        }
        else
        {
            if(dashTriggered)
            {
                if(lastFacingDirection == FacingDirection.left)
                {
                    currentVelocity.x = -dashSpeed;
                    
                }
                else
                {
                    currentVelocity.x = dashSpeed;
                }

                dashTriggered = false;

            }

            timeDashing += Time.deltaTime;

            if(timeDashing > dashDuration)
            {
                isDashing = false;
                timeDashing = 0f;
            }
        }

        //Apply the gravity that we calculate over time
        currentVelocity.y += gravity * Time.fixedDeltaTime;

        //
        if (wasJumpTriggered)
        {
            currentVelocity.y = initialJumpVelocity;
            wasJumpTriggered = false;
        }

        

        if(currentVelocity.y < terminalVelocity)
        {
            currentVelocity.y = terminalVelocity;
        }



        playerRB.linearVelocity = currentVelocity;
    }

    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 currentVelocity)
    {
        if (playerInput.x != 0)
        {
            if (zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
            {
                Debug.Log("In Circle While moving");
                gravity = 0f;
                currentVelocity.x += playerInput.x * acceleration * Time.deltaTime;
            }
            else
            {
                gravity = -2 * apexHeight / (apexTime * apexTime);
                currentVelocity.x += playerInput.x * acceleration * Time.deltaTime;
            }
            
        }
        else
        {

            if (zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
            {
                Debug.Log("In Circle While NOT moving");
                gravity = 0f;
            }
            else
            {
                gravity = -2 * apexHeight / (apexTime * apexTime);
                //Player is not pressing keys, so we are decelerating
                float changeInXVelocity = Mathf.Sign(currentVelocity.x) * deceleration * Time.deltaTime;

                //If the change would make the velocity switch directions, then stop
                if (Mathf.Abs(changeInXVelocity) > Mathf.Abs(currentVelocity.x))
                {
                    currentVelocity.x = 0f;
                }
                //Else, decelerate as normal
                else
                {
                    currentVelocity.x -= changeInXVelocity;
                }
            }
            
        }

        if (Mathf.Abs(currentVelocity.x) > maxSpeed)
        {
            currentVelocity.x = maxSpeed * Mathf.Sign(currentVelocity.x);

            //Mathf.Clamp(-maxSpeed, maxSpeed, );
        }

        return currentVelocity;
    }

   

    public bool IsWalking()
    {
        return playerRB.linearVelocity.x != 0;
    }
    public bool IsGrounded()
    {
        
        bool isGrounded = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance, groundMask);
        
        return isGrounded;
    }

    public bool IsTouchingWall()
    {
        Vector2 currentPosition = transform.position;

        bool topRightWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y + climbRaycastOffset), Vector2.right, groundCheckDistance, groundMask);
        bool topLeftWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y + climbRaycastOffset), Vector2.left, groundCheckDistance, groundMask);

        bool RightWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y), Vector2.right, groundCheckDistance, groundMask);
        bool LeftWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y), Vector2.left, groundCheckDistance, groundMask);

        bool bottomRightWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y - climbRaycastOffset), Vector2.right, groundCheckDistance, groundMask);
        bool bottomLeftWall = Physics2D.Raycast(new Vector2(currentPosition.x, currentPosition.y - climbRaycastOffset), Vector2.left, groundCheckDistance, groundMask);

        if(topRightWall || topLeftWall || bottomRightWall || bottomLeftWall || RightWall || LeftWall)
        {
            Debug.Log("Yep");
            return true;
        }
        else
        {
            return false;
        }
    }

    public FacingDirection GetFacingDirection()
    {
        if (playerRB.linearVelocityX > 0)
        {
            lastFacingDirection = FacingDirection.right;
        }
        else if (playerRB.linearVelocityX < 0)
        {
            lastFacingDirection = FacingDirection.left;
        }

        return lastFacingDirection;
    }
}
