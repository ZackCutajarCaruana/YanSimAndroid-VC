using UnityEngine;

[DefaultExecutionOrder(-400)]
public class InputManagerScript : MonoBehaviour
{
	public bool TappedUp;

	public bool TappedDown;

	public bool TappedRight;

	public bool TappedLeft;

	public bool DPadUp;

	public bool StickUp;

	public bool DPadDown;

	public bool StickDown;

	public bool DPadRight;

	public bool StickRight;

	public bool DPadLeft;

	public bool StickLeft;

	private void Update()
	{
		float dpadY = Input.GetAxis("DpadY");
		float dpadX = Input.GetAxis("DpadX");
		float vertical = Input.GetAxis("Vertical");
		float horizontal = Input.GetAxis("Horizontal");
		TappedUp = false;
		TappedDown = false;
		TappedRight = false;
		TappedLeft = false;
		if (dpadY > 0.5f)
		{
			TappedUp = !DPadUp;
			DPadUp = true;
			DPadDown = false;
		}
		else if (dpadY < -0.5f)
		{
			TappedDown = !DPadDown;
			DPadDown = true;
			DPadUp = false;
		}
		else
		{
			DPadUp = false;
			DPadDown = false;
		}
		if (!Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.S))
		{
			if (vertical > 0.5f)
			{
				TappedUp |= !StickUp;
				StickUp = true;
				StickDown = false;
			}
			else if (vertical < -0.5f)
			{
				TappedDown |= !StickDown;
				StickDown = true;
				StickUp = false;
			}
			else
			{
				StickUp = false;
				StickDown = false;
			}
		}
		if (dpadX > 0.5f)
		{
			TappedRight = !DPadRight;
			DPadRight = true;
			DPadLeft = false;
		}
		else if (dpadX < -0.5f)
		{
			TappedLeft = !DPadLeft;
			DPadLeft = true;
			DPadRight = false;
		}
		else
		{
			DPadRight = false;
			DPadLeft = false;
		}
		if (!Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D))
		{
			if (horizontal > 0.5f)
			{
				TappedRight = !StickRight;
				StickRight = true;
			}
			else if (horizontal < -0.5f)
			{
				TappedLeft = !StickLeft;
				StickLeft = true;
			}
			else
			{
				StickRight = false;
				StickLeft = false;
			}
		}
		if (horizontal < 0.5f && horizontal > -0.5f && dpadX < 0.5f && dpadX > -0.5f)
		{
			TappedRight = false;
			TappedLeft = false;
		}
		if (vertical < 0.5f && vertical > -0.5f && dpadY < 0.5f && dpadY > -0.5f)
		{
			TappedUp = false;
			TappedDown = false;
		}
		if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
		{
			TappedUp = true;
			NoStick();
		}
		if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
		{
			TappedDown = true;
			NoStick();
		}
		if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
		{
			TappedLeft = true;
			NoStick();
		}
		if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
		{
			TappedRight = true;
			NoStick();
		}
	}

	private void NoStick()
	{
		StickUp = false;
		StickDown = false;
		StickLeft = false;
		StickRight = false;
	}
}
