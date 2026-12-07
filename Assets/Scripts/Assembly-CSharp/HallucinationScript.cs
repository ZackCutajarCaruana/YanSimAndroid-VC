using UnityEngine;

public class HallucinationScript : MonoBehaviour
{
	public SkinnedMeshRenderer YandereHairRenderer;

	public SkinnedMeshRenderer YandereRenderer;

	public SkinnedMeshRenderer RivalHairRenderer;

	public SkinnedMeshRenderer RivalRenderer;

	public Animation YandereAnimation;

	public Animation RivalAnimation;

	public YandereScript Yandere;

	public Material Black;

	public bool Hallucinate;

	public float Alpha;

	public float Timer;

	public int Weapon;

	public string[] WeaponName;

	private SkinnedMeshRenderer[] silhouettes;
	private Material fadeMaterial;
	private string actorClip;
	private string rivalClip;

	private void Start()
	{
		silhouettes = new[] { YandereHairRenderer, YandereRenderer, RivalHairRenderer, RivalRenderer };
		fadeMaterial = new Material(Black);
		foreach (var mesh in silhouettes)
		{
			var slots = mesh.sharedMaterials;
			for (int i = 0; i < slots.Length; ++i) slots[i] = fadeMaterial;
			mesh.sharedMaterials = slots;
		}
		EndEffect();
	}

	private void Update()
	{
		if (Yandere.Sanity >= 33.33333f || Yandere.Aiming)
		{
			if (Hallucinate) EndEffect();
			Timer = 0f;
			return;
		}

		Timer += Time.deltaTime;
		if (!Hallucinate && Timer > 6f)
		{
			Weapon = Random.Range(1, 6);
			string prefix = "f02_" + WeaponName[Weapon] + "LowSanity";
			actorClip = prefix + "A_00";
			rivalClip = prefix + "B_00";
			Timer = 0f;
			if (YandereAnimation[actorClip] == null || RivalAnimation[rivalClip] == null) return;
			transform.SetPositionAndRotation(Yandere.transform.position + Yandere.transform.forward, Yandere.transform.rotation);
			foreach (var mesh in silhouettes) mesh.enabled = true;
			YandereAnimation.Rewind(actorClip);
			RivalAnimation.Rewind(rivalClip);
			YandereAnimation.Play(actorClip);
			RivalAnimation.Play(rivalClip);
			Hallucinate = true;
		}
		if (!Hallucinate) return;
		float elapsed = YandereAnimation[actorClip].time;
		if (!YandereAnimation.IsPlaying(actorClip) || elapsed >= YandereAnimation[actorClip].length || Timer >= 6f)
		{
			EndEffect();
			return;
		}
		Alpha = Mathf.MoveTowards(Alpha, elapsed < 3f ? 1f : 0f, Time.deltaTime / 3f);
		fadeMaterial.color = new Color(0f, 0f, 0f, Alpha);
	}

	private void EndEffect()
	{
		Hallucinate = false;
		Alpha = 0f;
		fadeMaterial.color = Color.clear;
		YandereAnimation.Stop();
		RivalAnimation.Stop();
		foreach (var mesh in silhouettes) mesh.enabled = false;
	}

	private void OnDisable()
	{
		if (fadeMaterial != null) EndEffect();
		Timer = 0f;
	}

	private void OnDestroy()
	{
		if (fadeMaterial != null) Destroy(fadeMaterial);
	}
}
