using KartGame.KartSystems;
using UnityEngine;

namespace HaloHaloRush
{
    public class HaloKartInput : BaseInput
    {
        public static bool Locked;

        public static bool HopHeld => !Locked && (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton5));
        public static bool HopPressed => !Locked && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.JoystickButton5));

        public override InputData GenerateInput()
        {
            if (Locked) return new InputData();
            bool accelerate = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.JoystickButton0) || Input.GetAxisRaw("Vertical") > 0.5f;
            bool brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.JoystickButton2) || Input.GetAxisRaw("Vertical") < -0.5f;
            return new InputData
            {
                Accelerate = accelerate,
                Brake = brake,
                TurnInput = Mathf.Clamp(Input.GetAxis("Horizontal"), -1f, 1f)
            };
        }
    }
}
