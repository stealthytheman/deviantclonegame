using System.IO.Compression;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControl : MonoBehaviour
{
    [Tooltip("Horizontal movement speed in units per second.")]
    public float moveSpeed = 5f;

    [SerializeField] private Animator animator;

    [Header("Audio")]
    [Tooltip("The audio clip to loop while walking.")]
    public AudioClip walkingClip;
    [Tooltip("The audio source to play the walking sound.")]
    public AudioSource walkingAudioSource;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (walkingAudioSource == null)
            walkingAudioSource = GetComponent<AudioSource>();

        // If we are returning to the city from a sub-scene, restore the position
        if (SceneTransitioner.SavedPlayerPosition.HasValue && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneTransitioner.SavedMainSceneName)
        {
            transform.position = SceneTransitioner.SavedPlayerPosition.Value;
            // We don't clear it here so multiple transitions can keep track, or clear it if preferred.
        }
    }

    void Update()
    {
        float horizontalInput = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                horizontalInput -= 1f;
                animator.SetBool("isRunning", true);
            }
            else
            {
                animator.SetBool("isRunning", false);
            }
            
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                horizontalInput += 1f;
                animator.SetBool("isRunning", true);
            }
        }

        if (Gamepad.current != null)
        {
            horizontalInput += Gamepad.current.leftStick.x.ReadValue();
        }
        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

        // Handle walking audio
        if (walkingAudioSource != null && walkingClip != null)
        {
            bool isMoving = Mathf.Abs(horizontalInput) > 0.01f;
            if (isMoving && !walkingAudioSource.isPlaying)
            {
                walkingAudioSource.clip = walkingClip;
                walkingAudioSource.loop = true;
                walkingAudioSource.Play();
            }
            else if (!isMoving && walkingAudioSource.isPlaying)
            {
                walkingAudioSource.Stop();
            }
        }

        Vector3 displacement = new Vector3(horizontalInput, 0f, 0f) * moveSpeed * Time.deltaTime;

        if (rb != null)
        {
            rb.MovePosition(rb.position + displacement);
        }
        else
        {
            transform.position += displacement;
        }
    }
}