using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    //These 4 variables are used to determine or store the values used in for jumping and gravity
    public float apexHeight;
    public float apexTime;
    public float gravity;
    float initialJumpVelocity;

    //Sets the limit for terminal velocity so the character can't fall faster than this
    public float terminalVelocity;

    //A bool value to track if a jump has already been executed
    private bool wasJumpTriggered = false;

    //An enum to track which direction the player faces, with these flipping the player sprite depending on which direction they are facing
    public enum FacingDirection
    {
        left, right
    }

  
    //A bool to keep track if the player is currently dashing
    private bool isDashing = false;

    //A public RigidBody2D variable called playerRB, it is passed the player characters rigidbody in the inspector
    public Rigidbody2D playerRB;

    //Used to determine how fast the player character can move, with these values being modified in the inspector
    public float accelerationTime;
    public float decelerationTime;
    public float maxSpeed;

    //A float value to determine how far out the ray casts should be to check for the ground
    public float groundCheckDistance;

    //Stores the value of the Ground layer mask in the inspector
    public LayerMask groundMask;

    //Store the acceleration and deceleration values, which are passed in the Start() function
    private float acceleration;
    private float deceleration;

    //This is storing the last direction that the character has been facing
    private FacingDirection lastFacingDirection = FacingDirection.right;

    //Tracks what inputs the player is doing
    private Vector2 playerInput;

    //Next 4 variables control the dash, including speed, duration how long they are dashing and if a dash has been triggered
    public float dashSpeed;
    public float dashDuration;
    private float timeDashing = 0f;
    private bool dashTriggered = false;

    //The upperlimit for how long coyote time can exist
    public float coyoteThreshold;

    //Keeps track of coyote time
    public float currentCoyoteTime;

    //tracks to see if an air dash has been triggered
    bool airDashTriggered = false;

    //Determines how fast the player character can air dash
    public float airDashSpeed;

    //The sprite renderer of the "zeroGZone", is passed in the inspector
    public SpriteRenderer zeroGZone;

    //How fast the player character can climb a wall
    public float climbSpeed;

    //Limits how fast the player can climb a wall
    public float climbSpeedThreshold;

    //An offset for the top and bottom raycasts to keep their distances similar
    public float climbRaycastOffset;

    //Custom gravity level while inside the zeroGZone, must be negative
    public float zoneGravityLevel;

    // Start is called before the first frame update
    void Start()
    {
        //Setting gravity and jumpVelocity
        gravity = -2 * apexHeight / (apexTime * apexTime);
        initialJumpVelocity = 2 * apexHeight / apexTime;

        

        //setting acceleration and deceleration
        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;
    }

    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
        

        //Check to see if the player is looking where to dash OR if they are in the zero g zone
        if(!airDashTriggered)
        {
            //If not execute MovementUpdate()
            MovementUpdate(playerInput);
        }
        
    }


    // Update is called once per frame
    void Update()
    {
        //If the player isn't on the ground increase currentCoyoteTime by time 
        if(!IsGrounded())
        {
            currentCoyoteTime += Time.deltaTime;
        }

        //else reset it to 0
        else
        {
            currentCoyoteTime = 0f;
        }

        //If the player is touching one of the walls and is pressing either the A or D key's
        if(IsTouchingWall() && (Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed))
        {
            //Increase the players y velocity
            Vector2 currentVelocity = playerRB.linearVelocity;
            currentVelocity.y += climbSpeed * Time.deltaTime;

            //If they are climbing to fast, cap the y value
            if(currentVelocity.y > climbSpeedThreshold)
            {
                currentVelocity.y = climbSpeedThreshold;
            }

            //set the rigidbody linearVelocity to currentVelocity
            playerRB.linearVelocity = currentVelocity;
        }

        //Stores what inputs are being held
        playerInput = new Vector2();
        
        //if a is being pressed, move them to the left
        if (Keyboard.current.aKey.isPressed)
        {
            playerInput.x -= 1f;
        }

        //if they are holding d then move them to the right
        if (Keyboard.current.dKey.isPressed)
        {
            playerInput.x += 1f;
        }

        //if the space key is pressed, set the dash variables to true
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            dashTriggered = true;
            isDashing = true;
        }

        //if the w key was pressed, and coyote time is less than the threshold, make wasJumpTriggered true
        if (Keyboard.current.wKey.wasPressedThisFrame && currentCoyoteTime < coyoteThreshold)
        {
            wasJumpTriggered = true;
        }
        
        //If the e key was pressed this frame and they aren't inside the zero g zone
        if(Keyboard.current.eKey.wasPressedThisFrame && !zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
        {
            //Set gravity to 0, stop the players velocity and set the rigidbodies linear velocity to it
            gravity = 0;
            Vector2 currentVelocity = playerRB.linearVelocity;

            currentVelocity.x = 0f;
            currentVelocity.y = 0f;

            playerRB.linearVelocity = currentVelocity;
        }
        
        //While the e key is being pressed and they aren't in the zero g zone draw a line from the player to the mouse
        if(Keyboard.current.eKey.isPressed && !zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
        {
            airDashTriggered = true;

            Vector3 worldMousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            worldMousePosition.z = 0f;

            Debug.DrawLine(transform.position, worldMousePosition, Color.red);
        }

        //If the e key is released, and they aren't in the zero G zone, reset gravity to its original value
        //set airDashTriggered to false and add the return value of MouseVector() to the players linearVelocity
        if(Keyboard.current.eKey.wasReleasedThisFrame && !zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
        {
            gravity = -2 * apexHeight / (apexTime * apexTime);

            airDashTriggered = false;

            playerRB.linearVelocity += MouseVector();

        }

    }

    

    //Calculates the vector from the player to the mouse, normalizes and multiplys that vector by the airDashSpeed value and returns it
    private Vector2 MouseVector()
    {
        Vector3 worldMousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        worldMousePosition.z = 0f;

        Vector2 vectorToMouse = worldMousePosition - transform.position;

        vectorToMouse = vectorToMouse.normalized;

        vectorToMouse *= airDashSpeed;

        return vectorToMouse;

    }

    //Responsible for moving the player character while dashing
    private void MovementUpdate(Vector2 playerInput)
    {
        //Grab the current linear velocity of the character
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
                //If a dash was triggered and they are facing left, subtract from current velocitys X value
                if(lastFacingDirection == FacingDirection.left)
                {
                    currentVelocity.x = -dashSpeed;
                    
                }
                //otherwise it equals the dash speed

                else
                {
                    currentVelocity.x = dashSpeed;
                }

                //set dash triggered back to false
                dashTriggered = false;

            }

            

            //while dashing, increase this value by time
            timeDashing += Time.deltaTime;

            //once it has passed its duraction, allow for a dash to occur again
            if(timeDashing > dashDuration)
            {
                isDashing = false;
                timeDashing = 0f;
            }
        }

        //If the player is inside the "zero g" zone, affect its gravity by 
        if (zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
        {
            //Apply the new gravity while inside the zone
            currentVelocity.y += zoneGravityLevel * Time.fixedDeltaTime;
        }
        else
        {
            //Apply the gravity that we calculate over time
            currentVelocity.y += gravity * Time.fixedDeltaTime;
        }

        

        //if a jump has been triggered set the Y value of currentVelocity to our initialJumpVelocity in the start function
        if (wasJumpTriggered)
        {
            currentVelocity.y = initialJumpVelocity;
            wasJumpTriggered = false;
        }

        
        //If the player is falling faster than our terminal velocity, set their speed to our terminal velocity
        if(currentVelocity.y < terminalVelocity)
        {
            currentVelocity.y = terminalVelocity;
        }


        //update the rigid bodies linear velocity to our new current velocity value
        playerRB.linearVelocity = currentVelocity;
    }

    //Moves the player character based on player input
    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 currentVelocity)
    {
        if (playerInput.x != 0)
        {
            //If the player isn't within the "zero g" zone, update their movements based on player input
            if(!zeroGZone.GetComponent<SpriteRenderer>().bounds.Contains(gameObject.transform.position))
            {
                //if the player is giving inputs, add them to the currentVelocity.x value by the acceleartion value over time
                currentVelocity.x += playerInput.x * acceleration * Time.deltaTime;
            }
                
            
            
        }
        else
        {
                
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

        //If the player is moving faster than we want, cap their speed
        if (Mathf.Abs(currentVelocity.x) > maxSpeed)
        {
            currentVelocity.x = maxSpeed * Mathf.Sign(currentVelocity.x);

            
        }

        //return the changed currentVelocity value
        return currentVelocity;
    }

   
    //If the player is moving return true, else false
    public bool IsWalking()
    {
        return playerRB.linearVelocity.x != 0;
    }
    //Checks to see if the player is touching the ground, if so return true, else false
    public bool IsGrounded()
    {
        
        bool isGrounded = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance, groundMask);
        
        return isGrounded;
    }

    //Checks to see if the player is touching either wall, if any of the ray casts return true, return true, else return false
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
            return true;
        }
        else
        {
            return false;
        }
    }

    //Returns an enum depending on which direction they are facing
    //used in the player visual script to properly update the sprite of the character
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
