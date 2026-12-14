using UnityEngine;
#if ENABLE_INPUT_SYSTEM 
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM 
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Player")]
        public float MoveSpeed = 2.0f;
        public float SprintSpeed = 5.335f;
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;
        public float SpeedChangeRate = 10.0f;

        public AudioSource AudioFootsteps;
        public AudioSource LandingAudio;
        public AudioSource AudioFoley;
        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        public float JumpHeight = 1.2f;
        public float Gravity = -15.0f;

        [Space(10)]
        public float JumpTimeout = 0.50f;
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        public bool Grounded = true;
        public float GroundedOffset = -0.14f;
        public float GroundedRadius = 0.28f;
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        public GameObject CinemachineCameraTarget;
        public float TopClamp = 70.0f;
        public float BottomClamp = -30.0f;
        public float CameraAngleOverride = 0.0f;
        public bool LockCameraPosition = false;

        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;
        private float _speed;
        private bool _resumingAfterDodge;
        private float _animationBlend;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;
        private float _jumpPressedUntil = float.NegativeInfinity;
        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;

#if ENABLE_INPUT_SYSTEM 
        private PlayerInput _playerInput;
#endif
        private Animator _animator;
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;
        private const float _threshold = 0.01f;
        private bool _hasAnimator;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
            }
        }

        private void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;
            _hasAnimator = TryGetComponent(out _animator);
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM 
            _playerInput = GetComponent<PlayerInput>();
#endif
            AssignAnimationIDs();
            _jumpTimeoutDelta = 0f;
            _fallTimeoutDelta = FallTimeout;
        }

        private void Update()
        {
            _hasAnimator = TryGetComponent(out _animator);

            // CORRIGIDO: checar chão ANTES de pular
            GroundedCheck();
            JumpAndGravity();
            Move();
        }

        private void LateUpdate()
        {
            CameraRotation();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
        }

        private float WorldScale => Mathf.Max(0.01f, transform.lossyScale.y);

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset * WorldScale,
                transform.position.z);
            Grounded = _verticalVelocity <= 0.1f && (_controller.isGrounded || Physics.CheckSphere(spherePosition, GroundedRadius * WorldScale, GroundLayers,
                QueryTriggerInteraction.Ignore));

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDGrounded, Grounded);
            }
        }

        private void CameraRotation()
        {
            if (_input.look.sqrMagnitude >= _threshold && !LockCameraPosition)
            {
                float sensitivity = GamePreferences.Instance != null ? GamePreferences.Instance.LookSensitivity : 1f;
                float deltaTimeMultiplier = (IsCurrentDeviceMouse ? 1.0f : Time.deltaTime) * sensitivity;
                _cinemachineTargetYaw += _input.look.x * deltaTimeMultiplier;
                _cinemachineTargetPitch += _input.look.y * deltaTimeMultiplier;
            }

            _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

            if (!CinemachineCameraTarget) return;
            CinemachineCameraTarget.transform.rotation = Quaternion.Euler(_cinemachineTargetPitch + CameraAngleOverride,
                _cinemachineTargetYaw, 0.0f);
        }

        private static readonly int RunToWalkState = Animator.StringToHash("Base Layer.Corrida para caminhada");
        private static readonly int WalkToIdleState = Animator.StringToHash("Base Layer.Caminhada para parado");
        private static readonly int LocomotionState = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
        private static readonly int TransitionSpeed = Animator.StringToHash("LocomotionTransitionSpeed");
        private float _previousMoveTarget = -1f;
        private bool _locomotionTransition;
        private float _transitionElapsed, _transitionDuration, _transitionTarget;
        private float _transitionStartSpeed, _transitionStartBlend;

        private static bool IsLocomotionState(AnimatorStateInfo state)
        {
            return state.fullPathHash == LocomotionState || state.fullPathHash == RunToWalkState || state.fullPathHash == WalkToIdleState;
        }

        private AnimatorStateInfo CurrentLocomotionState()
        {
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            if (_animator.IsInTransition(0))
            {
                var next = _animator.GetNextAnimatorStateInfo(0);
                if (IsLocomotionState(next)) state = next;
            }
            return state;
        }

        private void EndLocomotionTransition(bool returnToLocomotion)
        {
            if (!_locomotionTransition) return;
            _locomotionTransition = false;
            if (returnToLocomotion && _hasAnimator && _animator.enabled)
            {
                float phase = Mathf.Repeat(CurrentLocomotionState().normalizedTime, 1f);
                _animator.CrossFade(LocomotionState, .1f, 0, phase);
            }
        }

        private bool UpdateLocomotionTransition(float targetSpeed, float magnitude, float horizontalSpeed)
        {
            float previous = _previousMoveTarget;
            _previousMoveTarget = targetSpeed;
            if (!_hasAnimator || !_animator.enabled || !Grounded || _animator.GetBool(_animIDJump) || _animator.GetBool(_animIDFreeFall))
            {
                EndLocomotionTransition(false);
                return false;
            }
            var state = CurrentLocomotionState();
            if (!IsLocomotionState(state))
            {
                EndLocomotionTransition(false);
                return false;
            }
            if (_locomotionTransition && !Mathf.Approximately(targetSpeed, _transitionTarget))
                EndLocomotionTransition(targetSpeed > _transitionTarget);

            bool stopping = previous > 0 && targetSpeed == 0 && _animationBlend > .05f;
            bool slowingToWalk = previous > MoveSpeed + .1f && targetSpeed > 0 && targetSpeed <= MoveSpeed && _animationBlend > MoveSpeed + .1f;
            int destination = stopping ? WalkToIdleState : RunToWalkState;
            if (!_locomotionTransition && (stopping || slowingToWalk) && _animator.HasState(0, destination))
            {
                _locomotionTransition = true;
                _transitionElapsed = 0;
                _transitionDuration = stopping ? .24f : .22f;
                _transitionTarget = targetSpeed;
                _transitionStartSpeed = horizontalSpeed;
                _transitionStartBlend = _animationBlend;
                _animator.SetFloat(TransitionSpeed, _animationBlend);
                _animator.CrossFade(destination, .1f, 0, Mathf.Repeat(state.normalizedTime, 1f));
            }
            if (!_locomotionTransition) return false;

            _transitionElapsed += Time.deltaTime;
            float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_transitionElapsed / _transitionDuration));
            _speed = Mathf.Lerp(_transitionStartSpeed, targetSpeed * magnitude * WorldScale, blend);
            _animationBlend = Mathf.Lerp(_transitionStartBlend, targetSpeed, blend);
            _animator.SetFloat(TransitionSpeed, _animationBlend);
            if (_transitionElapsed >= _transitionDuration) EndLocomotionTransition(true);
            return true;
        }

        private void OnDisable()
        {
            _locomotionTransition = false;
            _previousMoveTarget = -1f;
        }


        public void ResumeAfterAirDodge()
        {
            ResumeAfterDodge();
            _verticalVelocity = 0f;
            _fallTimeoutDelta = 0f;
            if (!_hasAnimator || !_animator.enabled) return;

            _animator.SetBool(_animIDJump, false);
            _animator.SetBool(_animIDFreeFall, true);
            int inAir = Animator.StringToHash("Base Layer.InAir");
            if (_animator.HasState(0, inAir))
                _animator.CrossFadeInFixedTime(inAir, .08f, 0);
        }

        public void ResumeAfterDodge()
        {
            if (_input == null) return;
            float target = _input.move == Vector2.zero ? 0f : (_input.sprint ? SprintSpeed : MoveSpeed);
            float magnitude = _input.analogMovement ? _input.move.magnitude : 1f;
            _speed = target * WorldScale * magnitude;
            _animationBlend = target;
            _resumingAfterDodge = true;
            _locomotionTransition = false;
            _previousMoveTarget = target;
            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend);
                _animator.SetFloat(_animIDMotionSpeed, magnitude);
            }
        }

        public void ResetInteractionLocomotion()
        {
            _speed = 0f;
            _animationBlend = 0f;
            _locomotionTransition = false;
            _resumingAfterDodge = false;
            _previousMoveTarget = 0f;
            if (_input == null) _input = GetComponent<StarterAssetsInputs>();
            if (_input != null) { _input.move = Vector2.zero; _input.look = Vector2.zero; _input.jump = false; _input.sprint = false; }
            if (_animator == null) _animator = GetComponent<Animator>();
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetFloat("Speed", 0f);
                _animator.SetFloat("MotionSpeed", 1f);
                if (Grounded) { _animator.SetBool("Jump", false); _animator.SetBool("FreeFall", false); if (_animator.HasState(0, LocomotionState)) _animator.CrossFade(LocomotionState, .12f, 0, 0f); }
            }
        }
        private void Move()
        {
            float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;
            if (_input.move == Vector2.zero) targetSpeed = 0.0f;
            float stairFactor55=SolStairMotion55.SpeedMultiplier(transform,_input.move);if(stairFactor55<.99f)targetSpeed=Mathf.Min(targetSpeed*stairFactor55,MoveSpeed*stairFactor55);

            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float worldTargetSpeed = targetSpeed * WorldScale;
            // Discard the dash velocity when returning control to normal locomotion.
            if (_resumingAfterDodge) { currentHorizontalSpeed = _speed; _resumingAfterDodge = false; }
            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            bool transitioning = UpdateLocomotionTransition(targetSpeed, inputMagnitude, currentHorizontalSpeed);
            if (!transitioning)
            {
            if (currentHorizontalSpeed < worldTargetSpeed - speedOffset * WorldScale ||
                currentHorizontalSpeed > worldTargetSpeed + speedOffset * WorldScale)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, worldTargetSpeed * inputMagnitude,
                    Time.deltaTime * SpeedChangeRate * WorldScale);
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = worldTargetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, 1f-Mathf.Exp(-Time.deltaTime*12f));
            if (_animationBlend < 0.01f) _animationBlend = 0f;
            }

            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            if (_input.move != Vector2.zero)
            {
                if (!_mainCamera && Camera.main) _mainCamera = Camera.main.gameObject;
                float cameraYaw = _mainCamera ? _mainCamera.transform.eulerAngles.y : 0f;
                _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + cameraYaw;
                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity,
                    RotationSmoothTime);
                transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
            }

            Vector3 targetDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;

            Vector3 horizontalVelocity = targetDirection.normalized * _speed;
            if (gameObject.scene.name == "Jupiter_Arena" && TryGetComponent<JupiterParkour>(out var parkour))
                horizontalVelocity = parkour.AdjustMovement(horizontalVelocity, Grounded, _controller, _input.move != Vector2.zero);
            _controller.Move((horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);

            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend, .08f, Time.deltaTime);
                _animator.SetFloat(_animIDMotionSpeed, 1f);
            }
        }

        private float _lastGroundedAt = float.NegativeInfinity;

        private void JumpAndGravity()
        {
            #if ENABLE_INPUT_SYSTEM
            bool gameplayInput = _playerInput == null || (_playerInput.inputIsActive && _playerInput.currentActionMap != null && _playerInput.currentActionMap.name == "Player");
            bool pressed = gameplayInput && ((Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftAltKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame)) || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame));
            if (pressed) _jumpPressedUntil = Time.time + .2f;
#endif
            if (_input.jump) { _jumpPressedUntil = Time.time + .2f; _input.jump = false; }
            _jumpTimeoutDelta -= Time.deltaTime;
            if (Grounded)
            {
                _lastGroundedAt = Time.time;
                _fallTimeoutDelta = FallTimeout;

                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDJump, false);
                    _animator.SetBool(_animIDFreeFall, false);
                }

                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f * WorldScale;
                }

            }
            else if (_fallTimeoutDelta > 0f)
            {
                _fallTimeoutDelta -= Time.deltaTime;
            }
            else if (_hasAnimator)
            {
                _animator.SetBool(_animIDFreeFall, true);
            }

            bool canJump = Grounded || (_verticalVelocity <= 0f && Time.time - _lastGroundedAt <= .10f);
            if (canJump && _jumpPressedUntil >= Time.time && _jumpTimeoutDelta <= 0f)
            {
                _jumpPressedUntil = float.NegativeInfinity;
                _lastGroundedAt = float.NegativeInfinity;
                EndLocomotionTransition(false);
                _verticalVelocity = Mathf.Sqrt(JumpHeight * WorldScale * -2f * Gravity * WorldScale);
                Grounded = false;
                _jumpTimeoutDelta = JumpTimeout;
                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDGrounded, false);
                    _animator.SetBool(_animIDFreeFall, false);
                    _animator.SetBool(_animIDJump, true);
                }
            }

            if (_verticalVelocity < _terminalVelocity * WorldScale)
            {
                _verticalVelocity += Gravity * WorldScale * Time.deltaTime;
            }
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            Gizmos.DrawSphere(
                new Vector3(transform.position.x, transform.position.y - GroundedOffset * WorldScale, transform.position.z),
                GroundedRadius * WorldScale);
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (AudioFootsteps != null)
                    AudioFootsteps.Play();
                if (AudioFoley != null)
                    AudioFoley.Play();
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (LandingAudio != null)
                    LandingAudio.Play();
            }
        }
    }
}



