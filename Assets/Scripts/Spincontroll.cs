using UnityEngine;

public class TriggerAnimation : MonoBehaviour
{
    public Animator myAnimator;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            myAnimator.SetTrigger("SpinTrigger");
        }
    }
}