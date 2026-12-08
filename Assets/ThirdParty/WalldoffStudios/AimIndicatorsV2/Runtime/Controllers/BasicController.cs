using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Demo controller. Keyboard goes through <see cref="DemoKeyboard"/> so the
    /// demo runs when the project uses the Input System only.
    /// </summary>
    public class BasicController : MonoBehaviour
    {
        [SerializeField] private AimJoystick aimJoystick = null;
        [SerializeField] private JoystickBase moveJoystick = null;

        [SerializeField] private IndicatorController indicatorController = null;
        [SerializeField] private Transform avatarTransform = null;
        [SerializeField] private float speed = 5.0f;
        [SerializeField] private float rotationSmoothing = 1.0f;
        [SerializeField] private bool is2D = false;

        [Header("3D movement")]
        [SerializeField] private float gravity = -25.0f;
        [SerializeField] private float groundedVelocity = -2.0f;
        [SerializeField] private float terminalVelocity = -40.0f;

        [Header("FOV demo keys (1 = narrow, 2 = wide)")]
        [SerializeField] private float narrowFov = 25.0f;
        [SerializeField] private float wideFov = 120.0f;

        private Transform rotationTransform;
        private Transform[] childTransforms;

        private Vector2 moveDir;
        private Vector2 aimDir;

        private CharacterController characterController;
        private Rigidbody2D rigidBody2D;
        private float verticalVelocity;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Physics.simulationMode = SimulationMode.FixedUpdate;
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;

            aimJoystick = RequiredReference.Alive(
                aimJoystick,
                this,
                nameof(aimJoystick));
            moveJoystick = RequiredReference.Alive(
                moveJoystick,
                this,
                nameof(moveJoystick));
            indicatorController = RequiredReference.Alive(
                indicatorController,
                this,
                nameof(indicatorController));
            avatarTransform = RequiredReference.Alive(
                avatarTransform,
                this,
                nameof(avatarTransform));
            rotationTransform = indicatorController.transform;

            if (is2D == true)
            {
                rigidBody2D = RequiredReference.Component<Rigidbody2D>(this);

                int children = rotationTransform.childCount;
                childTransforms = new Transform[children];

                for (int i = 0; i < children; i++)
                {
                    Transform child = rotationTransform.GetChild(i);
                    childTransforms[i] = child;
                    Vector3 scale = child.localScale;
                    scale.x = -1;
                    child.localScale = scale;
                }
            }
            else
            {
                characterController =
                    RequiredReference.Component<CharacterController>(this);
            }

            indicatorController.SetWorldSpace(is2D);
            aimJoystick.Initialize();
            moveJoystick.Initialize();
        }

        private void OnEnable()
        {
            moveJoystick.JoystickUpdateDirection += UpdateMoveDir;
            aimJoystick.JoystickToggleAim += ToggleAim;
            aimJoystick.JoystickUpdateDirection += UpdateAimDir;
            aimJoystick.JoystickAttack += Attack;
        }

        private void OnDisable()
        {
            moveJoystick.JoystickUpdateDirection -= UpdateMoveDir;
            aimJoystick.JoystickToggleAim -= ToggleAim;
            aimJoystick.JoystickUpdateDirection -= UpdateAimDir;
            aimJoystick.JoystickAttack -= Attack;
        }

        private void Update()
        {
            SetMoveDir();

            if (DemoKeyboard.GetKeyDown(KeyCode.E)) indicatorController.ShotIndicator();
            if (DemoKeyboard.GetKeyDown(KeyCode.R)) indicatorController.IndicatorResetFillAmount();
            if (DemoKeyboard.GetKeyDown(KeyCode.G)) indicatorController.IndicatorToggleTexture(true);
            if (DemoKeyboard.GetKeyDown(KeyCode.F)) indicatorController.IndicatorToggleTexture(false);
            if (DemoKeyboard.GetKeyDown(KeyCode.Alpha1)) indicatorController.SetConeFOV(narrowFov);
            if (DemoKeyboard.GetKeyDown(KeyCode.Alpha2)) indicatorController.SetConeFOV(wideFov);

            RotateAim();
        }

        private bool usedKeyboardLastFrame;

        private void SetMoveDir()
        {
            Vector2 keyboardDir = Vector2.zero;
            if (DemoKeyboard.GetKey(KeyCode.A)) keyboardDir.x = -1.0f;
            if (DemoKeyboard.GetKey(KeyCode.D)) keyboardDir.x = 1.0f;
            if (DemoKeyboard.GetKey(KeyCode.W)) keyboardDir.y = 1.0f;
            if (DemoKeyboard.GetKey(KeyCode.S)) keyboardDir.y = -1.0f;

            if (keyboardDir != Vector2.zero)
            {
                moveDir = keyboardDir.normalized;
                usedKeyboardLastFrame = true;
            }
            else if (usedKeyboardLastFrame == true)
            {
                moveDir = Vector2.zero;
                usedKeyboardLastFrame = false;
            }
        }

        private void UpdateMoveDir(Vector2 dir)
        {
            moveDir = dir;
        }

        private void UpdateAimDir(Vector2 dir)
        {
            aimDir = dir;
            indicatorController.UpdateIndicatorAim(dir);
        }

        private void Attack(Vector2 attackDir)
        {
        }

        private void ToggleAim(bool toggle)
        {
            indicatorController.ToggleAim(toggle);
        }

        private void FixedUpdate()
        {
            MovePlayer();
        }

        private void MovePlayer()
        {
            if (is2D == true)
            {
                rigidBody2D.linearVelocity = moveDir * speed;
                return;
            }

            if (characterController.isGrounded == true && verticalVelocity < 0.0f)
            {
                // A small downward force keeps the controller snapped to uneven ground.
                verticalVelocity = Mathf.Min(groundedVelocity, 0.0f);
            }

            float appliedGravity = Mathf.Min(gravity, -0.01f);
            float appliedTerminalVelocity = Mathf.Min(terminalVelocity, groundedVelocity);
            verticalVelocity = Mathf.Max(
                verticalVelocity + appliedGravity * Time.fixedDeltaTime,
                appliedTerminalVelocity);

            Vector3 velocity = new Vector3(
                moveDir.x * speed,
                verticalVelocity,
                moveDir.y * speed);
            CollisionFlags collisionFlags =
                characterController.Move(velocity * Time.fixedDeltaTime);

            if ((collisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < 0.0f)
            {
                verticalVelocity = Mathf.Min(groundedVelocity, 0.0f);
            }
        }

        private void RotateAim()
        {
            float rotAngle = Mathf.Atan2(aimDir.x, aimDir.y) * Mathf.Rad2Deg;
            Quaternion currentRot = rotationTransform.localRotation;
            Quaternion targetRot = Quaternion.Euler(0.0f, rotAngle, 0.0f);

            if (is2D == true)
            {
                targetRot = Quaternion.Euler(0.0f, 0.0f, 0.0f - rotAngle);

                //rotates indicators (2D)
                foreach (Transform child in childTransforms)
                {
                    Vector3 euler = child.localEulerAngles;
                    currentRot = Quaternion.Euler(euler);
                    child.localRotation = Quaternion.Slerp(currentRot, targetRot, rotationSmoothing * Time.deltaTime);
                }

                //rotates avatar (2D)
                currentRot = avatarTransform.localRotation;
                targetRot = Quaternion.Euler(0.0f, 0.0f, -180.0f - rotAngle);
                avatarTransform.localRotation = Quaternion.Slerp(currentRot, targetRot, rotationSmoothing * Time.deltaTime);
            }
            else
            {
                //rotates indicator parent (3D)
                rotationTransform.localRotation = Quaternion.Slerp(currentRot, targetRot, rotationSmoothing * Time.deltaTime);

                //rotates avatar (3D)
                avatarTransform.localRotation = Quaternion.Slerp(avatarTransform.localRotation, targetRot, rotationSmoothing * Time.deltaTime);
            }
        }
    }
}
