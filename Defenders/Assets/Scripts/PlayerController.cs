using System;
using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PhotonView))]
public class PlayerController : MonoBehaviourPun
{
    [Header("Movement")]
    public ShipMovement movement;

    [Header("Input System")]
    [SerializeField]
    private InputActionProperty moveAction;
    [SerializeField]
    private InputActionProperty strafeAction;
    [SerializeField]
    private InputActionProperty lookAction;
    [SerializeField]
    private InputActionProperty rollAction;

    [Header("Look Settings")]
    public float mouseLookSensitivity = 0.15f;
    public float controllerLookSensitivity = 1f;

    [Header("Combat")]
    public Transform firePoint;
    public string bulletPrefabName = "PhotonBullet";
    public float fireRate = 6f;
    public int bulletDamage = 20;

    [Header("Hit Feedback")]
    public Renderer[] flashRenderers;
    public float flashDuration = 0.10f;
    public DamagePopup damagePopupPrefab;
    public Transform popupAnchor;

    [Header("Combat Input")]
    [SerializeField]
    private InputActionProperty fireAction;

    [Header("Role Ability")]
    [SerializeField]
    private InputActionProperty abilityAction;
    public float interceptorDashImpulse = 35f;
    public float interceptorDashCooldown = 5f;
    public float guardianShieldCooldown = 12f;
    public string guardianShieldPrefabName = "GuardianShield";
    public float guardianShieldDuration = 6f;

    private InputAction runtimeMoveAction;
    private InputAction runtimeStrafeAction;
    private InputAction runtimeLookAction;
    private InputAction runtimeRollAction;
    private InputAction runtimeFireAction;
    private InputAction runtimeAbilityAction;
    private bool ownsMoveAction;
    private bool ownsStrafeAction;
    private bool ownsLookAction;
    private bool ownsRollAction;
    private bool ownsFireAction;
    private bool ownsAbilityAction;
    private float nextFireTime;
    private float nextAbilityTime;
    private bool _dead;

    void Awake()
    {
        if (movement == null)
        {
            movement = GetComponent<ShipMovement>() ?? GetComponentInChildren<ShipMovement>() ?? GetComponentInParent<ShipMovement>();
        }

        if (movement == null)
        {
            Debug.LogWarning("PlayerController: Missing ShipMovement reference. Movement input will be ignored.", this);
        }
    }

    void OnEnable()
    {
        EnableAction(moveAction, CreateDefaultMoveAction, ref runtimeMoveAction, ref ownsMoveAction);
        EnableAction(strafeAction, CreateDefaultStrafeAction, ref runtimeStrafeAction, ref ownsStrafeAction);
        EnableAction(lookAction, CreateDefaultLookAction, ref runtimeLookAction, ref ownsLookAction);
        EnableAction(rollAction, CreateDefaultRollAction, ref runtimeRollAction, ref ownsRollAction);
        EnableAction(fireAction, CreateDefaultFireAction, ref runtimeFireAction, ref ownsFireAction);
        EnableAction(abilityAction, () => new InputAction(name: "Ability", type: InputActionType.Button), ref runtimeAbilityAction, ref ownsAbilityAction);
    }

    void OnDisable()
    {
        DisableAction(ref runtimeMoveAction, ref ownsMoveAction);
        DisableAction(ref runtimeStrafeAction, ref ownsStrafeAction);
        DisableAction(ref runtimeLookAction, ref ownsLookAction);
        DisableAction(ref runtimeRollAction, ref ownsRollAction);
        DisableAction(ref runtimeFireAction, ref ownsFireAction);
        DisableAction(ref runtimeAbilityAction, ref ownsAbilityAction);
    }

    void Update()
    {
        if (!photonView.IsMine) return;

        HandleMovement();
        HandleFire();
        HandleAbility();
    }

    private void HandleMovement()
    {
        if (movement == null) return;

        Vector3 translation = ReadTranslationInput();
        Vector3 rotation = ReadRotationInput();
        movement.SetInput(translation, rotation);
    }

    private void HandleFire()
    {
        if (firePoint == null || string.IsNullOrEmpty(bulletPrefabName) || fireRate <= 0f)
            return;

        if (!WantsToFire() || Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + (1f / fireRate);
        object[] data = { PhotonNetwork.LocalPlayer.ActorNumber, bulletDamage };

        PhotonNetwork.Instantiate(
            bulletPrefabName,
            firePoint.position,
            firePoint.rotation,
            0,
            data);
    }

    private void HandleAbility()
    {
        if (!CanUseAbility())
            return;

        if (!WantsToUseAbility())
            return;

        string role = NetRoleUtility.GetRole(photonView.Owner);
        bool activated = false;

        if (role == NetRoles.Interceptor)
        {
            activated = TryInterceptorDash();
            if (activated)
                nextAbilityTime = Time.time + Mathf.Max(0.1f, interceptorDashCooldown);
        }
        else if (role == NetRoles.Guardian)
        {
            activated = TryDeployGuardianShield();
            if (activated)
                nextAbilityTime = Time.time + Mathf.Max(0.1f, guardianShieldCooldown);
        }
    }

    private bool CanUseAbility() => photonView.IsMine && Time.time >= nextAbilityTime;

    private bool TryInterceptorDash()
    {
        if (movement == null || movement.Body == null)
            return false;

        movement.Body.AddForce(transform.forward * interceptorDashImpulse, ForceMode.VelocityChange);
        return true;
    }

    private bool TryDeployGuardianShield()
    {
        if (string.IsNullOrEmpty(guardianShieldPrefabName))
            return false;

        Transform anchor = EarthDefenseManager.Instance != null
            ? (EarthDefenseManager.Instance.ShieldAnchor != null ? EarthDefenseManager.Instance.ShieldAnchor : EarthDefenseManager.Instance.EarthCenter)
            : null;

        Vector3 position = anchor != null ? anchor.position : transform.position;
        Quaternion rotation = anchor != null ? anchor.rotation : Quaternion.identity;

        PhotonNetwork.Instantiate(
            guardianShieldPrefabName,
            position,
            rotation,
            0,
            new object[] { guardianShieldDuration });
        return true;
    }

    public void Die()
    {
        if (_dead)
            return;

        _dead = true;

        if (!photonView.IsMine)
            return;

        if (GameLoopManager.Instance == null || GameLoopManager.Instance.photonView == null)
        {
            Debug.LogWarning("PlayerController: Cannot report death because GameLoopManager is missing.", this);
            return;
        }

        GameLoopManager.Instance.photonView.RPC(
            nameof(GameLoopManager.RPC_ReportDeathToMaster),
            RpcTarget.MasterClient,
            PhotonNetwork.LocalPlayer.ActorNumber);
    }

    private bool WantsToFire()
    {
        if (runtimeFireAction != null && runtimeFireAction.WasPressedThisFrame())
            return true;

#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
            return true;

        var gamepad = Gamepad.current;
        if (gamepad != null && gamepad.rightTrigger.ReadValue() > 0.1f)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetButton("Fire1"))
            return true;
#endif
        return false;
    }

    private bool WantsToUseAbility()
    {
        if (runtimeAbilityAction != null && runtimeAbilityAction.WasPressedThisFrame())
            return true;

#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.leftShiftKey.wasPressedThisFrame)
            return true;

        var gamepad = Gamepad.current;
        if (gamepad != null && gamepad.leftStickButton.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.LeftShift))
            return true;
#endif
        return false;
    }

    #region Input Helpers

    private void EnableAction(InputActionProperty property, Func<InputAction> defaultFactory, ref InputAction runtime, ref bool owns)
    {
        if (property.action != null)
        {
            runtime = property.action;
            owns = false;
        }
        else if (defaultFactory != null)
        {
            runtime = defaultFactory();
            owns = true;
        }

        if (runtime != null && !runtime.enabled)
            runtime.Enable();
    }

    private void DisableAction(ref InputAction runtime, ref bool owns)
    {
        if (runtime == null) return;

        runtime.Disable();
        if (owns)
            runtime.Dispose();

        runtime = null;
        owns = false;
    }

    private InputAction CreateDefaultMoveAction()
    {
        var action = new InputAction(name: "Move", type: InputActionType.Value, expectedControlType: "Vector2");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        action.AddBinding("<Gamepad>/leftStick");
        return action;
    }

    private InputAction CreateDefaultStrafeAction()
    {
        var action = new InputAction(name: "Strafe", type: InputActionType.Value, expectedControlType: "Vector2");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/space")
            .With("Down", "<Keyboard>/leftCtrl")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/e")
            .With("Down", "<Keyboard>/c")
            .With("Left", "<Keyboard>/j")
            .With("Right", "<Keyboard>/l");
        action.AddBinding("<Gamepad>/dpad");
        return action;
    }

    private InputAction CreateDefaultLookAction()
    {
        var action = new InputAction(name: "Look", type: InputActionType.Value, expectedControlType: "Vector2");
        action.AddBinding("<Mouse>/delta").WithProcessor($"scaleVector2(x={mouseLookSensitivity},y={mouseLookSensitivity})");
        action.AddBinding("<Gamepad>/rightStick").WithProcessor($"scaleVector2(x={controllerLookSensitivity},y={controllerLookSensitivity})");
        return action;
    }

    private InputAction CreateDefaultRollAction()
    {
        var action = new InputAction(name: "Roll", type: InputActionType.Value, expectedControlType: "Axis");
        action.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/q")
            .With("Positive", "<Keyboard>/e");
        action.AddCompositeBinding("1DAxis")
            .With("Negative", "<Gamepad>/leftShoulder")
            .With("Positive", "<Gamepad>/rightShoulder");
        return action;
    }

    private InputAction CreateDefaultFireAction()
    {
        var action = new InputAction(name: "Fire", type: InputActionType.Button, expectedControlType: "Button");
        action.AddBinding("<Mouse>/leftButton");
        action.AddBinding("<Gamepad>/rightTrigger");
        action.AddBinding("<Keyboard>/space");
        return action;
    }

    private Vector3 ReadTranslationInput()
    {
        Vector3 translation = Vector3.zero;

        if (runtimeMoveAction != null)
        {
            Vector2 move = runtimeMoveAction.ReadValue<Vector2>();
            translation.z = move.y;
        }

        if (runtimeStrafeAction != null)
        {
            Vector2 strafe = runtimeStrafeAction.ReadValue<Vector2>();
            translation.x = strafe.x;
            translation.y = strafe.y;
        }

        translation = ApplyFallbackTranslation(translation);

        translation.x = Mathf.Clamp(translation.x, -1f, 1f);
        translation.y = Mathf.Clamp(translation.y, -1f, 1f);
        translation.z = Mathf.Clamp(translation.z, -1f, 1f);
        return translation;
    }

    private Vector3 ReadRotationInput()
    {
        Vector3 rotation = Vector3.zero;

        if (runtimeLookAction != null)
        {
            Vector2 look = runtimeLookAction.ReadValue<Vector2>();
            rotation.y = look.x;
            rotation.x = -look.y;
        }

        if ((runtimeRollAction != null) && Mathf.Approximately(rotation.z, 0f))
        {
            rotation.z = runtimeRollAction.ReadValue<float>();
        }

        if (Mathf.Approximately(rotation.y, 0f) && runtimeMoveAction != null)
        {
            rotation.y = runtimeMoveAction.ReadValue<Vector2>().x;
        }

        rotation = ApplyFallbackRotation(rotation);

        rotation.x = Mathf.Clamp(rotation.x, -1f, 1f);
        rotation.y = Mathf.Clamp(rotation.y, -1f, 1f);
        rotation.z = Mathf.Clamp(rotation.z, -1f, 1f);
        return rotation;
    }

    private Vector3 ApplyFallbackTranslation(Vector3 current)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (Mathf.Approximately(current.z, 0f))
                current.z = BoolToFloat(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) - BoolToFloat(keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            if (Mathf.Approximately(current.x, 0f))
                current.x = BoolToFloat(keyboard.dKey.isPressed) - BoolToFloat(keyboard.aKey.isPressed);
            if (Mathf.Approximately(current.y, 0f))
                current.y = BoolToFloat(keyboard.spaceKey.isPressed || keyboard.eKey.isPressed) - BoolToFloat(keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed);
        }

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 left = gamepad.leftStick.ReadValue();
            if (Mathf.Approximately(current.z, 0f))
                current.z = left.y;
            if (Mathf.Approximately(current.x, 0f))
                current.x = left.x;
            if (Mathf.Approximately(current.y, 0f))
                current.y = gamepad.rightTrigger.ReadValue() - gamepad.leftTrigger.ReadValue();
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(current.z, 0f))
            current.z = Input.GetAxisRaw("Vertical");
        if (Mathf.Approximately(current.x, 0f))
            current.x = Input.GetAxisRaw("Horizontal");
        if (Mathf.Approximately(current.y, 0f))
        {
            float up = (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E)) ? 1f : 0f;
            float down = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) ? 1f : 0f;
            current.y = up - down;
        }
#endif
        return current;
    }

    private Vector3 ApplyFallbackRotation(Vector3 current)
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseLookSensitivity;
            if (Mathf.Approximately(current.y, 0f))
                current.y = Mathf.Clamp(delta.x, -1f, 1f);
            if (Mathf.Approximately(current.x, 0f))
                current.x = Mathf.Clamp(-delta.y, -1f, 1f);
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (Mathf.Approximately(current.z, 0f))
                current.z = BoolToFloat(keyboard.eKey.isPressed) - BoolToFloat(keyboard.qKey.isPressed);
            if (Mathf.Approximately(current.y, 0f))
                current.y = BoolToFloat(keyboard.rightArrowKey.isPressed) - BoolToFloat(keyboard.leftArrowKey.isPressed);
            if (Mathf.Approximately(current.x, 0f))
                current.x = BoolToFloat(keyboard.pageUpKey.isPressed) - BoolToFloat(keyboard.pageDownKey.isPressed);
        }

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 look = gamepad.rightStick.ReadValue() * controllerLookSensitivity;
            if (Mathf.Approximately(current.y, 0f))
                current.y = Mathf.Clamp(look.x, -1f, 1f);
            if (Mathf.Approximately(current.x, 0f))
                current.x = Mathf.Clamp(-look.y, -1f, 1f);
            if (Mathf.Approximately(current.z, 0f))
                current.z = gamepad.rightShoulder.isPressed ? 1f : gamepad.leftShoulder.isPressed ? -1f : 0f;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(current.y, 0f))
            current.y = Input.GetAxis("Mouse X") * mouseLookSensitivity;
        if (Mathf.Approximately(current.x, 0f))
            current.x = -Input.GetAxis("Mouse Y") * mouseLookSensitivity;
        if (Mathf.Approximately(current.z, 0f))
            current.z = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
#endif
        return current;
    }

    private static float BoolToFloat(bool state) => state ? 1f : 0f;

    #endregion

    void OnCollisionEnter(Collision collision)
    {
        if (!photonView.IsMine)
            return;

        if (!collision.gameObject.CompareTag("Bullet"))
            return;

        var bullet = collision.gameObject.GetComponent<Bullet>();
        if (bullet == null)
            return;

        if (bullet.OwnerActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
            return;

        photonView.RPC(nameof(RpcHitFeedback), RpcTarget.All, bullet.Damage);

        var health = GetComponent<PlayerHealth>();
        bullet.RequestDestroy();

        if (health == null)
        {
            Debug.LogWarning("PlayerController: Missing PlayerHealth component for damage handling.", this);
            return;
        }

        int remainingHp = Mathf.Clamp(health.CurrentHp - bullet.Damage, 0, health.maxHp);
        bool killed = remainingHp <= 0;
        health.OnHitByBullet(bullet.OwnerActorNumber, bullet.Damage, killed);
        health.TakeDamage(bullet.Damage);
    }

    [PunRPC]
    void RpcHitFeedback(int damage)
    {
        if (damagePopupPrefab && popupAnchor)
        {
            var popup = Instantiate(damagePopupPrefab, popupAnchor.position, Quaternion.identity);
            popup.Init(damage);
        }

        StartCoroutine(FlashRed());
    }

    IEnumerator FlashRed()
    {
        if (flashRenderers == null || flashRenderers.Length == 0)
            yield break;

        var originalColors = new Color[flashRenderers.Length];
        for (int i = 0; i < flashRenderers.Length; i++)
            originalColors[i] = flashRenderers[i].material.color;

        for (int i = 0; i < flashRenderers.Length; i++)
            flashRenderers[i].material.color = Color.red;

        yield return new WaitForSeconds(flashDuration);

        for (int i = 0; i < flashRenderers.Length; i++)
            flashRenderers[i].material.color = originalColors[i];
    }
}
