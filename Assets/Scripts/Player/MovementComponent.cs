using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class MovementComponent : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private float moveSpeed;
    [SerializeField] private float jumpForce;
    [SerializeField] private uint doubleJumps = 1;
    private GameplayActions _gameplayActions;

    private InputAction _moveAction;
    private Rigidbody2D _rb;

    private bool _jumpRequested = false;
    private bool _isGrounded = false;
    private uint _availableDoubleJumps;

    void Awake()
    {
        _availableDoubleJumps = doubleJumps;
    }
    void Start()
    {
        _gameplayActions = new GameplayActions();
        _gameplayActions.Enable();
        
        _gameplayActions.Player.Jump.performed += OnJumpPerformed;
        _rb = GetComponent<Rigidbody2D>();
        if (_rb == null) {
            _rb = gameObject.AddComponent<Rigidbody2D>();
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext obj)
    
    {
        if (_isGrounded || (doubleJumps != 0 && _availableDoubleJumps >= doubleJumps))
        {
            _jumpRequested = true;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            _isGrounded = true;
            _availableDoubleJumps = doubleJumps;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground")) _isGrounded = false;
    }
    // Update is called once per frame
    void Update()
    {
    }

    private void FixedUpdate()
    {
        Vector2 rbVel = _rb.linearVelocity;
        rbVel.x = _gameplayActions.Player.Move.ReadValue<float>() * moveSpeed;
        _rb.linearVelocity = rbVel;

        if (_jumpRequested)
        {
            _rb.AddForce(Vector2.up * jumpForce);
            if (!_isGrounded) --_availableDoubleJumps;
            _jumpRequested = false;
            Debug.Log(_availableDoubleJumps);
        }
    }
}
