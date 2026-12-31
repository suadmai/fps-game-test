// CHANGE LOG
// 
// CHANGES || version VERSION
//
// "Enable/Disable Headbob, Changed look rotations - should result in reduced camera jitters" || version 1.0.1

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
    using UnityEditor;
    using System.Net;
#endif

public class FirstPersonController : MonoBehaviour
{
    private Rigidbody rb;

    #region Camera Movement Variables

    public Camera playerCamera;
    public bool InspectingWeapon { get; set; }

    public float fov = 60f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 50f;

    // Crosshair
    public bool lockCursor = true;
    public bool crosshair = true;
    public Sprite crosshairImage;
    public Color crosshairColor = Color.white;

    // Internal Variables
    private float yaw = 0.0f;
    private float pitch = 0.0f;

    [Min(0.1f)] public float cameraRecoilResponse = 16f;
    private Vector2 pendingCameraRecoil;

    [Header("Jump and Landing Camera Motion")]
    public bool enableJumpLandingShake = true;
    [Min(0f)] public float jumpShakeStrength = 1f;
    [Min(0f)] public float landingShakeStrength = 1f;
    private float cameraShakeOffset, cameraShakeVelocity;
    private float cameraShakePitch, cameraShakePitchVelocity;
    private Vector3 lastCameraShakeOffset;
    private bool shakeWasAirborne;
    private float shakeAirTime, shakeFallSpeed;

    void AddMovementCameraImpulse(float verticalImpulse, float pitchImpulse)
    {
        if (!enableJumpLandingShake) return;
        cameraShakeVelocity += verticalImpulse;
        cameraShakePitchVelocity += pitchImpulse;
    }

    // Critically damped spring: smooth at different frame rates and settles without drifting.
    static void AdvanceCameraSpring(ref float position, ref float velocity, float response, float dt)
    {
        float term = velocity + response * position;
        float decay = Mathf.Exp(-response * dt);
        position = (position + term * dt) * decay;
        velocity = (velocity - response * term * dt) * decay;
    }

    void UpdateMovementCameraShake(float dt)
    {
        if (!playerCamera) return;
        playerCamera.transform.localPosition -= lastCameraShakeOffset;
        if (!enableJumpLandingShake)
        {
            cameraShakeOffset = cameraShakeVelocity = cameraShakePitch = cameraShakePitchVelocity = 0f;
        }
        AdvanceCameraSpring(ref cameraShakeOffset, ref cameraShakeVelocity, 15f, dt);
        AdvanceCameraSpring(ref cameraShakePitch, ref cameraShakePitchVelocity, 16f, dt);
        lastCameraShakeOffset = Vector3.up * cameraShakeOffset;
        playerCamera.transform.localPosition += lastCameraShakeOffset;
    }

    void TrackLandingCameraShake(float dt)
    {
        if (!rb) return;
        float verticalSpeed = rb.linearVelocity.y;
        if (!isGrounded || verticalSpeed > 0.5f) shakeWasAirborne = true;
        if (!shakeWasAirborne) return;
        shakeAirTime += dt;
        shakeFallSpeed = Mathf.Max(shakeFallSpeed, -verticalSpeed);
        if (isGrounded && verticalSpeed > -0.35f && verticalSpeed <= 0.5f && shakeAirTime >= 0.12f)
        {
            if (shakeFallSpeed > 1.2f)
            {
                float impact = Mathf.Clamp01(shakeFallSpeed / 8f) * Mathf.Max(0f, landingShakeStrength);
                AddMovementCameraImpulse(-0.75f * impact, 32f * impact);
            }
            shakeWasAirborne = false;
            shakeAirTime = shakeFallSpeed = 0f;
        }
    }

    private void OnDisable()
    {
        if (playerCamera) playerCamera.transform.localPosition -= lastCameraShakeOffset;
        lastCameraShakeOffset = Vector3.zero;
        cameraShakeOffset = cameraShakeVelocity = cameraShakePitch = cameraShakePitchVelocity = 0f;
        shakeWasAirborne = false;
        shakeAirTime = shakeFallSpeed = 0f;
    }

    // Queue recoil so shots blend into mouse look over several frames.
    public void AddCameraRecoil(float verticalKick, float horizontalKick)
    {
        if (!cameraCanMove || InspectingWeapon || !playerCamera) return;
        pendingCameraRecoil += new Vector2(-Mathf.Abs(verticalKick),
            Random.Range(-Mathf.Abs(horizontalKick), Mathf.Abs(horizontalKick)));
    }
    private Image crosshairObject;

    #region Camera Zoom Variables

    public bool enableZoom = true;
    public bool holdToZoom = false;
    public KeyCode zoomKey = KeyCode.Mouse1;
    public float zoomFOV = 30f;
    public float zoomStepTime = 5f;

    public float maxSlideTime = 2f;
    public float slideForce = 1000f;
    private float slideTimer;

    // Internal Variables
    private bool isZoomed = false;

    #endregion
    #endregion

    #region Movement Variables

    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    public float maxVelocityChange = 10f;

    // Internal Variables
    private bool isWalking = false;

    #region Sprint

    public bool enableSprint = true;
    public bool unlimitedSprint = false;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public float sprintSpeed = 7f;
    public float sprintDuration = 5f;
    public float sprintCooldown = .5f;
    public float sprintFOV = 80f;
    public float sprintFOVStepTime = 10f;

    // Sprint Bar
    public bool useSprintBar = true;
    public bool hideBarWhenFull = true;
    public Image sprintBarBG;
    public Image sprintBar;
    public float sprintBarWidthPercent = .3f;
    public float sprintBarHeightPercent = .015f;

    // Internal Variables
    private CanvasGroup sprintBarCG;
    private bool isSprinting = false;
    private float sprintAnimationElapsed;
    private float sprintRemaining;
    private float sprintBarWidth;
    private float sprintBarHeight;
    private bool isSprintCooldown = false;
    private float sprintCooldownReset;

    #endregion

    #region Jump

    public bool enableJump = true;
    public KeyCode jumpKey = KeyCode.Space;
    public float jumpPower = 5f;

    // Internal Variables
    private bool isGrounded = false;

    #endregion

    #region Crouch

    public bool enableCrouch = true;
    public bool holdToCrouch = true;
    public KeyCode crouchKey = KeyCode.LeftControl;
    public float crouchHeight = .75f;
    public float speedReduction = .5f;
    public float crouchDownSpeed = 5;

    // Internal Variables
    private bool isCrouched = false;
    private Vector3 originalScale;
    private Vector3 previousHight;

    #endregion
    #endregion

    #region Head Bob

    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);

    // Internal Variables
    private Vector3 jointOriginalPos;
    private float timer = 0;

    #endregion

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        crosshairObject = GetComponentInChildren<Image>();

        // Set internal variables
        playerCamera.fieldOfView = fov;
        originalScale = transform.localScale;
        jointOriginalPos = joint.localPosition;

        if (!unlimitedSprint)
        {
            sprintRemaining = sprintDuration;
            sprintCooldownReset = sprintCooldown;
        }
    }

    void Start()
    {
        if(lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        if(crosshair && crosshairObject)
        {
            crosshairObject.sprite = crosshairImage;
            crosshairObject.color = crosshairColor;
        }
        else if (crosshairObject)
        {
            crosshairObject.gameObject.SetActive(false);
        }

        #region Sprint Bar

        sprintBarCG = GetComponentInChildren<CanvasGroup>();

        if(useSprintBar && sprintBarBG && sprintBar)
        {
            sprintBarBG.gameObject.SetActive(true);
            sprintBar.gameObject.SetActive(true);

            float screenWidth = Screen.width;
            float screenHeight = Screen.height;

            sprintBarWidth = screenWidth * sprintBarWidthPercent;
            sprintBarHeight = screenHeight * sprintBarHeightPercent;

            sprintBarBG.rectTransform.sizeDelta = new Vector3(sprintBarWidth, sprintBarHeight, 0f);
            sprintBar.rectTransform.sizeDelta = new Vector3(sprintBarWidth - 2, sprintBarHeight - 2, 0f);

            if(hideBarWhenFull && sprintBarCG)
            {
                sprintBarCG.alpha = 0;
            }
        }
        else
        {
            if (sprintBarBG) sprintBarBG.gameObject.SetActive(false);
            if (sprintBar) sprintBar.gameObject.SetActive(false);
        }

        #endregion
    }

    float camRotation;

    private void Update()
    {
        // if(isSprinting){
        //     print("sprint!");
        // }
        // else if(!isSprinting){
        //     print("not sprint!");
        // }
        #region Camera

        UpdateMovementCameraShake(Time.deltaTime);

        // Control camera movement
        if(cameraCanMove && !InspectingWeapon)
        {
            float recoilFraction = 1f - Mathf.Exp(-Mathf.Max(0.1f, cameraRecoilResponse) * Time.deltaTime);
            Vector2 recoilStep = pendingCameraRecoil * recoilFraction;
            pendingCameraRecoil -= recoilStep;
            pitch += recoilStep.x;
            yaw = transform.localEulerAngles.y + Input.GetAxis("Mouse X") * mouseSensitivity + recoilStep.y;

            if (!invertCamera)
            {
                pitch -= mouseSensitivity * Input.GetAxis("Mouse Y");
            }
            else
            {
                // Inverted Y
                pitch += mouseSensitivity * Input.GetAxis("Mouse Y");
            }

            // Clamp pitch between lookAngle
            pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

            transform.localEulerAngles = new Vector3(0, yaw, 0);
            playerCamera.transform.localEulerAngles = new Vector3(pitch + cameraShakePitch, 0, 0);
        }
        else
        {
            pendingCameraRecoil = Vector2.zero;
        }

        #region Camera Zoom

        if (enableZoom)
        {
            if (InspectingWeapon && isZoomed)
            {
                isZoomed = false;
                if (holdToZoom) enableSprint = true;
            }
            // Changes isZoomed when key is pressed
            // Behavior for toogle zoom
            if(!InspectingWeapon && Input.GetKeyDown(zoomKey) && !holdToZoom && !isSprinting)
            {
                if (!isZoomed)
                {
                    isZoomed = true;
                }
                else
                {
                    isZoomed = false;
                }
            }

            // Changes isZoomed when key is pressed
            // Behavior for hold to zoom
            if(holdToZoom /*&& !isSprinting*/)
            {
                if(!InspectingWeapon && Input.GetKeyDown(zoomKey))
                {
                    isZoomed = true;
                    enableSprint = false;
                }
                else if(Input.GetKeyUp(zoomKey))
                {
                    isZoomed = false;
                    enableSprint = true;
                }
            }

            // Lerps camera.fieldOfView to allow for a smooth transistion
            if(isZoomed)
            {
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, zoomFOV, zoomStepTime * Time.deltaTime);
            }
            else if(!isZoomed && !isSprinting)
            {
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, fov, zoomStepTime * Time.deltaTime);
            }
        }

        #endregion
        #endregion

        #region Sprint

        Vector3 sprintVelocity = rb ? rb.linearVelocity : Vector3.zero;
        bool makingSprintProgress = sprintVelocity.x * sprintVelocity.x + sprintVelocity.z * sprintVelocity.z > 0.04f;
        bool canAnimateSprint = isGrounded && sprintVelocity.y <= 0.5f && makingSprintProgress;
        if (!isSprinting) sprintAnimationElapsed = 0f;
        else if (canAnimateSprint) sprintAnimationElapsed += Time.deltaTime;

        var weaponManager = GetComponentInChildren<WeaponManager>();
        var weapon = weaponManager ? weaponManager.CurrentWeapon : null;
        if (weapon && weapon.animator)
        {
            bool jogging = isSprinting && weapon.SupportsJogAnimation && sprintAnimationElapsed < weapon.jogBeforeSprintDuration;
            weapon.SetJogAnimation(jogging);
            weapon.animator.SetBool("Sprint", isSprinting && !jogging);
            weapon.animator.SetBool("Idle", !isSprinting);
            // Pause only the locomotion state, leaving shoot and equip transitions responsive.
            weapon.SetSprintAnimationPlayback(!isSprinting || canAnimateSprint);
        }
        else if (!weaponManager)
        {
            var gunAnimation = GetComponentInChildren<GunAnimationController>();
            if (gunAnimation && gunAnimation.animator)
            {
                if (isSprinting) gunAnimation.Sprinting();
                else if (isWalking) gunAnimation.Walking();
                else gunAnimation.Idling();
            }
        }

        if(enableSprint)
        {
            if(isSprinting)
            {
                isZoomed = false;
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime);

                // Drain sprint remaining while sprinting
                if(!unlimitedSprint)
                {
                    sprintRemaining -= 1 * Time.deltaTime;
                    if (sprintRemaining <= 0)
                    {
                        isSprinting = false;
                        isSprintCooldown = true;
                    }
                }
            }
            else
            {
                // Regain sprint while not sprinting
                sprintRemaining = Mathf.Clamp(sprintRemaining += 1 * Time.deltaTime, 0, sprintDuration);
            }

            // Handles sprint cooldown 
            // When sprint remaining == 0 stops sprint ability until hitting cooldown
            if(isSprintCooldown)
            {
                sprintCooldown -= 1 * Time.deltaTime;
                if (sprintCooldown <= 0)
                {
                    isSprintCooldown = false;
                }
            }
            else
            {
                sprintCooldown = sprintCooldownReset;
            }

            // Handles sprintBar 
            if(useSprintBar && sprintBar && !unlimitedSprint)
            {
                float sprintRemainingPercent = sprintRemaining / sprintDuration;
                sprintBar.transform.localScale = new Vector3(sprintRemainingPercent, 1f, 1f);
            }
        }

        #endregion

        #region Jump

        // Gets input and calls jump method
        if(enableJump && Input.GetKeyDown(jumpKey) && isGrounded)
        {
            Jump();
        }

        #endregion

        #region Crouch

        if (enableCrouch)
        {
            if(!isSprinting){
                if(Input.GetKeyDown(crouchKey) && !holdToCrouch)
                {
                    Crouch();
                }
                
                if(Input.GetKeyDown(crouchKey) && holdToCrouch)
                {
                    isCrouched = false;
                    Crouch();
                }
                else if(Input.GetKeyUp(crouchKey) && holdToCrouch)
                {
                    isCrouched = true;
                    Crouch();
                }
            }
            else if(isSprinting){
                if(Input.GetKeyDown(crouchKey) && !holdToCrouch && isWalking)
                {
                    print("slide!");
                    //Slide();
                }
            }
            
        }

        #endregion

        CheckGround();
        TrackLandingCameraShake(Time.deltaTime);

        if (enableHeadBob || bobWeight > 0f)
        {
            HeadBob();
        }
    }

    void FixedUpdate()
    {
        #region Movement

        // if(isWalking){
        //     GetComponentInChildren<GunAnimationController>().Walking();
        // }
        // else if (!isWalking){
        //     GetComponentInChildren<GunAnimationController>().Idling();
        // }


        if (playerCanMove)
        {
            // Calculate how fast we should be moving
            Vector3 targetVelocity = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));

            // Checks if player is walking and isGrounded
            // Will allow head bob
            if (targetVelocity.sqrMagnitude > 0.0001f && isGrounded)
            {
                isWalking = true;
            }
            else
            {
                isWalking = false;
            }

            // All movement calculations while sprint is active
            if (enableSprint && Input.GetKey(sprintKey) && (unlimitedSprint || sprintRemaining > 0f) && !isSprintCooldown)
            {
                bool hasMovementInput = targetVelocity.sqrMagnitude > 0.0001f;
                targetVelocity = transform.TransformDirection(targetVelocity) * sprintSpeed;

                // Apply a force that attempts to reach our target velocity
                Vector3 velocity = rb.linearVelocity;
                Vector3 velocityChange = (targetVelocity - velocity);
                velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
                velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
                velocityChange.y = 0;

                // Velocity correction approaches zero at full speed; movement input is stable.
                if (hasMovementInput)
                {
                    isSprinting = true;

                    if (isCrouched)
                    {
                        Crouch();
                    }
                    
                    if (hideBarWhenFull && !unlimitedSprint && sprintBarCG)
                    {
                        sprintBarCG.alpha += 5 * Time.deltaTime;
                    }
                }
                else{
                    isSprinting = false;
                }

                rb.AddForce(velocityChange, ForceMode.VelocityChange);
            }
            // All movement calculations while walking
            else
            {
                isSprinting = false;

                if (hideBarWhenFull && sprintBarCG && sprintRemaining == sprintDuration)
                {
                    sprintBarCG.alpha -= 3 * Time.deltaTime;
                }

                targetVelocity = transform.TransformDirection(targetVelocity) * walkSpeed;

                // Apply a force that attempts to reach our target velocity
                Vector3 velocity = rb.linearVelocity;
                Vector3 velocityChange = (targetVelocity - velocity);
                velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
                velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
                velocityChange.y = 0;

                rb.AddForce(velocityChange, ForceMode.VelocityChange);
            }
        }
        else
        {
            isWalking = false;
            isSprinting = false;
        }

        #endregion
    }

    public bool GetSprint(){
        return isSprinting;
    }

    // Sets isGrounded based on a raycast sent straigth down from the player object
    private void CheckGround()
    {
        Vector3 origin = new Vector3(transform.position.x, 1+transform.position.y - (transform.localScale.y * .5f), transform.position.z);
        Vector3 direction = transform.TransformDirection(Vector3.down);
        float distance = 0.75f;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, distance))
        {
            Debug.DrawRay(origin, direction * distance, Color.red);
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }

    private void Jump()
    {
        // Adds force to the player rigidbody to jump
        if (isGrounded && !isCrouched)
        {
            rb.AddForce(0f, jumpPower, 0f, ForceMode.Impulse);
            isGrounded = false;
            shakeWasAirborne = true;
            shakeAirTime = shakeFallSpeed = 0f;
            AddMovementCameraImpulse(0.35f * Mathf.Max(0f, jumpShakeStrength), -14f * Mathf.Max(0f, jumpShakeStrength));
        }

        // When crouched and using toggle system, will uncrouch for a jump
        if(isCrouched && !holdToCrouch)
        {
            Crouch();
        }
    }

    private void Crouch()
    {
        // Stands player up to full height
        // Brings walkSpeed back up to original speed

        Vector3 original = new Vector3(originalScale.x, originalScale.y, originalScale.z);
        Vector3 crouch = new Vector3(originalScale.x, crouchHeight, originalScale.z);
        Vector3 velocity = Vector3.zero; 

        if(isGrounded){
            if(isCrouched)
            {
                //gameObject.GetComponent<CapsuleCollider>().center = new Vector3(0,1,0);
                transform.localScale = Vector3.Lerp(original, crouch, Time.deltaTime);
                walkSpeed /= speedReduction;

                isCrouched = false;
            }
            // Crouches player down to set height
            // Reduces walkSpeed
            else
            {   
                transform.localScale = Vector3.Lerp(crouch, original, Time.deltaTime);
                //transform.position -= new Vector3(0,crouchHeight,0);
                //gameObject.GetComponent<CapsuleCollider>().center = new Vector3(0,crouchHeight,0);
                walkSpeed *= speedReduction;

                isCrouched = true;
            }
        }
    }

    /*private void Slide(){
        
        rb = GetComponent<Rigidbody>();
        Vector3 original = new Vector3(originalScale.x, originalScale.y, originalScale.z);
        Vector3 crouch = new Vector3(originalScale.x, crouchHeight, originalScale.z);

        transform.localScale = Vector3.Lerp(crouch, original, Time.deltaTime);

        slideTimer = maxSlideTime;
        print("time remaining : "+slideTimer);
        playerCanMove = false;
        enableCrouch = false;
        rb.AddForce(transform.forward * 200f, ForceMode.Force);
        slideTimer -= Time.time;
        
        if(slideTimer <= 0){
        playerCanMove = true;
        enableCrouch = true;
        transform.localScale = Vector3.Lerp(original, crouch, Time.deltaTime);
        print("slide timed out");
        }
    }*/

    private float bobWeight;

    private void HeadBob()
    {
        Vector3 velocity = rb.linearVelocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        float pace = Mathf.Clamp(speed / Mathf.Max(0.1f, walkSpeed), 0f, 1.6f);
        bool moving = enableHeadBob && isGrounded && Mathf.Abs(velocity.y) < 0.55f && speed > 0.1f;
        float strength = moving ? Mathf.Min(pace, 1.3f) : 0f;
        if (Input.GetMouseButton(1)) strength *= 0.22f;
        bobWeight = Mathf.MoveTowards(bobWeight, strength, Time.deltaTime * 8f);
        if (bobWeight == 0f)
        {
            timer = 0f;
            joint.localPosition = jointOriginalPos;
            return;
        }

        // One lateral cycle per stride, two vertical footfalls.
        if (moving)
            timer = Mathf.Repeat(timer + Time.deltaTime * bobSpeed * 0.66f * pace, 2f * Mathf.PI);
        float side = Mathf.Sin(timer);
        float step = Mathf.Sin(2f * timer);
        Vector3 offset = new Vector3(side * bobAmount.x, step * bobAmount.y,
            Mathf.Sin(2f * timer + 0.5f) * bobAmount.z);
        joint.localPosition = jointOriginalPos + offset * bobWeight;
    }
}



// Custom Editor
#if UNITY_EDITOR
    [CustomEditor(typeof(FirstPersonController)), InitializeOnLoadAttribute]
    public class FirstPersonControllerEditor : Editor
    {
    FirstPersonController fpc;
    SerializedObject SerFPC;

    private void OnEnable()
    {
        fpc = (FirstPersonController)target;
        SerFPC = new SerializedObject(fpc);
    }

    public override void OnInspectorGUI()
    {
        SerFPC.Update();

        EditorGUILayout.Space();
        GUILayout.Label("Modular First Person Controller", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16 });
        GUILayout.Label("By Jess Case", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, fontSize = 12 });
        GUILayout.Label("version 1.0.1", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, fontSize = 12 });
        EditorGUILayout.Space();

        #region Camera Setup

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Camera Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.playerCamera = (Camera)EditorGUILayout.ObjectField(new GUIContent("Camera", "Camera attached to the controller."), fpc.playerCamera, typeof(Camera), true);
        fpc.fov = EditorGUILayout.Slider(new GUIContent("Field of View", "The camera’s view angle. Changes the player camera directly."), fpc.fov, fpc.zoomFOV, 179f);
        fpc.cameraCanMove = EditorGUILayout.ToggleLeft(new GUIContent("Enable Camera Rotation", "Determines if the camera is allowed to move."), fpc.cameraCanMove);

        GUI.enabled = fpc.cameraCanMove;
        fpc.invertCamera = EditorGUILayout.ToggleLeft(new GUIContent("Invert Camera Rotation", "Inverts the up and down movement of the camera."), fpc.invertCamera);
        fpc.mouseSensitivity = EditorGUILayout.Slider(new GUIContent("Look Sensitivity", "Determines how sensitive the mouse movement is."), fpc.mouseSensitivity, .1f, 10f);
        fpc.cameraRecoilResponse = EditorGUILayout.Slider(new GUIContent("Camera Recoil Response", "How quickly each shot's camera kick is applied. Lower values feel smoother."), fpc.cameraRecoilResponse, 2f, 40f);
        fpc.maxLookAngle = EditorGUILayout.Slider(new GUIContent("Max Look Angle", "Determines the max and min angle the player camera is able to look."), fpc.maxLookAngle, 40, 90);
        GUI.enabled = true;

        fpc.lockCursor = EditorGUILayout.ToggleLeft(new GUIContent("Lock and Hide Cursor", "Turns off the cursor visibility and locks it to the middle of the screen."), fpc.lockCursor);

        fpc.crosshair = EditorGUILayout.ToggleLeft(new GUIContent("Auto Crosshair", "Determines if the basic crosshair will be turned on, and sets is to the center of the screen."), fpc.crosshair);

        // Only displays crosshair options if crosshair is enabled
        if(fpc.crosshair) 
        { 
            EditorGUI.indentLevel++; 
            EditorGUILayout.BeginHorizontal(); 
            EditorGUILayout.PrefixLabel(new GUIContent("Crosshair Image", "Sprite to use as the crosshair.")); 
            fpc.crosshairImage = (Sprite)EditorGUILayout.ObjectField(fpc.crosshairImage, typeof(Sprite), false);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            fpc.crosshairColor = EditorGUILayout.ColorField(new GUIContent("Crosshair Color", "Determines the color of the crosshair."), fpc.crosshairColor);
            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--; 
        }

        EditorGUILayout.Space();

        #region Camera Zoom Setup

        GUILayout.Label("Zoom", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableZoom = EditorGUILayout.ToggleLeft(new GUIContent("Enable Zoom", "Determines if the player is able to zoom in while playing."), fpc.enableZoom);

        GUI.enabled = fpc.enableZoom;
        fpc.holdToZoom = EditorGUILayout.ToggleLeft(new GUIContent("Hold to Zoom", "Requires the player to hold the zoom key instead if pressing to zoom and unzoom."), fpc.holdToZoom);
        fpc.zoomKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Zoom Key", "Determines what key is used to zoom."), fpc.zoomKey);
        fpc.zoomFOV = EditorGUILayout.Slider(new GUIContent("Zoom FOV", "Determines the field of view the camera zooms to."), fpc.zoomFOV, .1f, fpc.fov);
        fpc.zoomStepTime = EditorGUILayout.Slider(new GUIContent("Step Time", "Determines how fast the FOV transitions while zooming in."), fpc.zoomStepTime, .1f, 10f);
        GUI.enabled = true;

        #endregion

        #endregion

        #region Movement Setup

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Movement Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.playerCanMove = EditorGUILayout.ToggleLeft(new GUIContent("Enable Player Movement", "Determines if the player is allowed to move."), fpc.playerCanMove);

        GUI.enabled = fpc.playerCanMove;
        fpc.walkSpeed = EditorGUILayout.Slider(new GUIContent("Walk Speed", "Determines how fast the player will move while walking."), fpc.walkSpeed, .1f, fpc.sprintSpeed);
        GUI.enabled = true;

        EditorGUILayout.Space();

        #region Sprint

        GUILayout.Label("Sprint", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableSprint = EditorGUILayout.ToggleLeft(new GUIContent("Enable Sprint", "Determines if the player is allowed to sprint."), fpc.enableSprint);

        GUI.enabled = fpc.enableSprint;
        fpc.unlimitedSprint = EditorGUILayout.ToggleLeft(new GUIContent("Unlimited Sprint", "Determines if 'Sprint Duration' is enabled. Turning this on will allow for unlimited sprint."), fpc.unlimitedSprint);
        fpc.sprintKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Sprint Key", "Determines what key is used to sprint."), fpc.sprintKey);
        fpc.sprintSpeed = EditorGUILayout.Slider(new GUIContent("Sprint Speed", "Determines how fast the player will move while sprinting."), fpc.sprintSpeed, fpc.walkSpeed, 20f);

        //GUI.enabled = !fpc.unlimitedSprint;
        fpc.sprintDuration = EditorGUILayout.Slider(new GUIContent("Sprint Duration", "Determines how long the player can sprint while unlimited sprint is disabled."), fpc.sprintDuration, 1f, 20f);
        fpc.sprintCooldown = EditorGUILayout.Slider(new GUIContent("Sprint Cooldown", "Determines how long the recovery time is when the player runs out of sprint."), fpc.sprintCooldown, .1f, fpc.sprintDuration);
        //GUI.enabled = true;

        fpc.sprintFOV = EditorGUILayout.Slider(new GUIContent("Sprint FOV", "Determines the field of view the camera changes to while sprinting."), fpc.sprintFOV, fpc.fov, 179f);
        fpc.sprintFOVStepTime = EditorGUILayout.Slider(new GUIContent("Step Time", "Determines how fast the FOV transitions while sprinting."), fpc.sprintFOVStepTime, .1f, 20f);

        fpc.useSprintBar = EditorGUILayout.ToggleLeft(new GUIContent("Use Sprint Bar", "Determines if the default sprint bar will appear on screen."), fpc.useSprintBar);

        // Only displays sprint bar options if sprint bar is enabled
        if(fpc.useSprintBar)
        {
            EditorGUI.indentLevel++;

            EditorGUILayout.BeginHorizontal();
            fpc.hideBarWhenFull = EditorGUILayout.ToggleLeft(new GUIContent("Hide Full Bar", "Hides the sprint bar when sprint duration is full, and fades the bar in when sprinting. Disabling this will leave the bar on screen at all times when the sprint bar is enabled."), fpc.hideBarWhenFull);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Bar BG", "Object to be used as sprint bar background."));
            fpc.sprintBarBG = (Image)EditorGUILayout.ObjectField(fpc.sprintBarBG, typeof(Image), true);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Bar", "Object to be used as sprint bar foreground."));
            fpc.sprintBar = (Image)EditorGUILayout.ObjectField(fpc.sprintBar, typeof(Image), true);
            EditorGUILayout.EndHorizontal();


            EditorGUILayout.BeginHorizontal();
            fpc.sprintBarWidthPercent = EditorGUILayout.Slider(new GUIContent("Bar Width", "Determines the width of the sprint bar."), fpc.sprintBarWidthPercent, .1f, .5f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            fpc.sprintBarHeightPercent = EditorGUILayout.Slider(new GUIContent("Bar Height", "Determines the height of the sprint bar."), fpc.sprintBarHeightPercent, .001f, .025f);
            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--;
        }
        GUI.enabled = true;

        EditorGUILayout.Space();

        #endregion

        #region Jump

        GUILayout.Label("Jump", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableJump = EditorGUILayout.ToggleLeft(new GUIContent("Enable Jump", "Determines if the player is allowed to jump."), fpc.enableJump);

        GUI.enabled = fpc.enableJump;
        fpc.jumpKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Jump Key", "Determines what key is used to jump."), fpc.jumpKey);
        fpc.jumpPower = EditorGUILayout.Slider(new GUIContent("Jump Power", "Determines how high the player will jump."), fpc.jumpPower, .1f, 20f);
        GUI.enabled = true;
        fpc.enableJumpLandingShake = EditorGUILayout.ToggleLeft(new GUIContent("Jump and Landing Camera Shake"), fpc.enableJumpLandingShake);
        if (fpc.enableJumpLandingShake)
        {
            fpc.jumpShakeStrength = EditorGUILayout.Slider("Jump Shake Strength", fpc.jumpShakeStrength, 0f, 3f);
            fpc.landingShakeStrength = EditorGUILayout.Slider("Landing Shake Strength", fpc.landingShakeStrength, 0f, 3f);
        }

        EditorGUILayout.Space();

        #endregion

        #region Crouch

        GUILayout.Label("Crouch", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableCrouch = EditorGUILayout.ToggleLeft(new GUIContent("Enable Crouch", "Determines if the player is allowed to crouch."), fpc.enableCrouch);

        GUI.enabled = fpc.enableCrouch;
        fpc.holdToCrouch = EditorGUILayout.ToggleLeft(new GUIContent("Hold To Crouch", "Requires the player to hold the crouch key instead if pressing to crouch and uncrouch."), fpc.holdToCrouch);
        fpc.crouchKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Crouch Key", "Determines what key is used to crouch."), fpc.crouchKey);
        fpc.crouchHeight = EditorGUILayout.Slider(new GUIContent("Crouch Height", "Determines the y scale of the player object when crouched."), fpc.crouchHeight, .1f, 1);
        fpc.speedReduction = EditorGUILayout.Slider(new GUIContent("Speed Reduction", "Determines the percent 'Walk Speed' is reduced by. 1 being no reduction, and .5 being half."), fpc.speedReduction, .1f, 1);
        GUI.enabled = true;
        fpc.crouchDownSpeed = EditorGUILayout.Slider(new GUIContent("Crouch Down Speed", "Determines the speed of the character go to crouch position"), fpc.crouchDownSpeed, .1f, 10);
        GUI.enabled = true;

        #endregion

        #endregion

        #region Head Bob

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Head Bob Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.enableHeadBob = EditorGUILayout.ToggleLeft(new GUIContent("Enable Head Bob", "Determines if the camera will bob while the player is walking."), fpc.enableHeadBob);
        

        GUI.enabled = fpc.enableHeadBob;
        fpc.joint = (Transform)EditorGUILayout.ObjectField(new GUIContent("Camera Joint", "Joint object position is moved while head bob is active."), fpc.joint, typeof(Transform), true);
        fpc.bobSpeed = EditorGUILayout.Slider(new GUIContent("Speed", "Determines how often a bob rotation is completed."), fpc.bobSpeed, 1, 20);
        fpc.bobAmount = EditorGUILayout.Vector3Field(new GUIContent("Bob Amount", "Determines the amount the joint moves in both directions on every axes."), fpc.bobAmount);
        GUI.enabled = true;

        #endregion

        //Sets any changes from the prefab
        if(GUI.changed)
        {
            EditorUtility.SetDirty(fpc);
            Undo.RecordObject(fpc, "FPC Change");
            SerFPC.ApplyModifiedProperties();
        }
    }

}

#endif