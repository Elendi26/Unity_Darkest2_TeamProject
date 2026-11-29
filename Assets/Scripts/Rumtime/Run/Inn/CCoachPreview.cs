using UnityEngine;

public class CCoachPreview
{
	#region 상수
	private static readonly Vector3 STAGE_POSITION = new Vector3(0f, -500f, 0f);
	private const int TEXTURE_DEPTH = 24;
	#endregion

	#region 내부 변수
	private GameObject _stage;
	private RenderTexture _texture;
	#endregion

	// 찍은 그림 (보이는 동안만)
	public Texture Texture => _texture;

	public bool Show(int width, int height, float yaw, float pitch, float fov, Color lightColor, float lightIntensity)
	{
		Hide();

		CCoach3DView source = Object.FindFirstObjectByType<CCoach3DView>();

		if (source == null)
		{
			return false;
		}

		// 꺼 둔 무대 아래로 복제 → 스크립트의 Awake 가 돌기 전에 떼어낼 수 있다
		_stage = new GameObject("CoachPreviewStage");
		_stage.SetActive(false);
		_stage.transform.position = STAGE_POSITION;

		Transform reference = source.transform;

		CloneInto(source.gameObject, reference);

		// 달리는 동안 말은 마차에서 떨어져 따로 움직인다 (CHorseTeam) → 같은 자리에 함께 복제
		CHorseTeam team = Object.FindFirstObjectByType<CHorseTeam>();

		if (team != null)
		{
			CloneInto(team.gameObject, reference);
		}

		_stage.SetActive(true);

		if (!TryGetBounds(_stage, out Bounds bounds))
		{
			Hide();
			return false;
		}

		_texture = new RenderTexture(Mathf.Max(16, width), Mathf.Max(16, height), TEXTURE_DEPTH, RenderTextureFormat.ARGB32);
		_texture.name = "CoachPreview";

		// 마차 상자의 꼭짓점이 화면 안에 꼭 들어오는 거리 → 구로 재면 긴 마차가 작게 나온다
		Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
		float radius = bounds.extents.magnitude;
		float aspect = (float)_texture.width / _texture.height;
		float distance = GetFitDistance(bounds, look, fov, aspect);
		Vector3 cameraPosition = bounds.center - look * Vector3.forward * distance;

		Camera camera = new GameObject("CoachPreviewCamera").AddComponent<Camera>();

		camera.transform.SetParent(_stage.transform, false);
		camera.transform.SetPositionAndRotation(cameraPosition, look);
		camera.clearFlags = CameraClearFlags.SolidColor;
		camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
		camera.fieldOfView = fov;
		camera.nearClipPlane = Mathf.Max(0.01f, distance - radius * 2f);
		camera.farClipPlane = distance + radius * 2f;
		camera.targetTexture = _texture;

		// 마차만 비추는 조명 → 멀리 있어 여관 방에는 닿지 않는다
		Light light = new GameObject("CoachPreviewLight").AddComponent<Light>();

		light.transform.SetParent(_stage.transform, false);
		light.transform.position = cameraPosition + Vector3.up * radius;
		light.type = LightType.Point;
		light.range = distance * 3f;
		light.color = lightColor;
		light.intensity = lightIntensity;

		return true;
	}

	public void Hide()
	{
		if (_stage != null)
		{
			Object.Destroy(_stage);
			_stage = null;
		}

		if (_texture != null)
		{
			_texture.Release();
			Object.Destroy(_texture);
			_texture = null;
		}
	}

	// 상자 가운데를 보며 → 꼭짓점마다 화면 가장자리(여백 5%)에 닿는 거리 중 가장 먼 것
	private static float GetFitDistance(Bounds bounds, Quaternion look, float fov, float aspect)
	{
		float tanV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 0.95f;
		float tanH = tanV * aspect;
		Quaternion toCamera = Quaternion.Inverse(look);
		Vector3 min = bounds.min;
		Vector3 max = bounds.max;
		float distance = 0.01f;

		for (int c = 0; c < 8; c++)
		{
			Vector3 corner = new Vector3
				(
				(c & 1) == 0 ? min.x : max.x,
				(c & 2) == 0 ? min.y : max.y,
				(c & 4) == 0 ? min.z : max.z
				);
			Vector3 p = toCamera * (corner - bounds.center);

			distance = Mathf.Max(distance, Mathf.Abs(p.x) / tanH - p.z, Mathf.Abs(p.y) / tanV - p.z);
		}

		return distance;
	}

	// 마차 기준 자리를 그대로 지켜 무대 아래에 복제한다
	private void CloneInto(GameObject source, Transform reference)
	{
		Quaternion toLocal = Quaternion.Inverse(reference.rotation);
		GameObject clone = Object.Instantiate(source, _stage.transform);

		clone.transform.localPosition = toLocal * (source.transform.position - reference.position);
		clone.transform.localRotation = toLocal * source.transform.rotation;
		clone.transform.localScale = source.transform.lossyScale;
		StripClone(clone);
	}

	// 보이기만 하면 된다 → 관절·스크립트·소리·충돌을 떼고, 말 애니메이션 이벤트(발굽 소리)를 끈다
	private static void StripClone(GameObject clone)
	{
		// 관절은 진짜 마차 몸체에 이어져 있다 → 남기면 진짜 마차를 끌어당긴다
		Joint[] joints = clone.GetComponentsInChildren<Joint>(true);

		for (int i = 0; i < joints.Length; i++)
		{
			Object.DestroyImmediate(joints[i]);
		}

		// 나중에 붙은 스크립트가 앞의 것을 요구할 수 있다 (CCoachPhysics → CCoach3DView) → 뒤에서부터 뗀다
		MonoBehaviour[] scripts = clone.GetComponentsInChildren<MonoBehaviour>(true);

		for (int i = scripts.Length - 1; i >= 0; i--)
		{
			if (scripts[i] != null)
			{
				Object.DestroyImmediate(scripts[i]);
			}
		}

		AudioSource[] sounds = clone.GetComponentsInChildren<AudioSource>(true);

		for (int i = 0; i < sounds.Length; i++)
		{
			sounds[i].enabled = false;
		}

		Collider[] colliders = clone.GetComponentsInChildren<Collider>(true);

		for (int i = 0; i < colliders.Length; i++)
		{
			colliders[i].enabled = false;
		}

		Rigidbody[] bodies = clone.GetComponentsInChildren<Rigidbody>(true);

		for (int i = 0; i < bodies.Length; i++)
		{
			bodies[i].isKinematic = true;
			bodies[i].detectCollisions = false;
		}

		// 등불 빛·불꽃·먼지 같은 효과는 빼고 마차 모양만
		Light[] lights = clone.GetComponentsInChildren<Light>(true);

		for (int i = 0; i < lights.Length; i++)
		{
			lights[i].enabled = false;
		}

		ParticleSystem[] particles = clone.GetComponentsInChildren<ParticleSystem>(true);

		for (int i = 0; i < particles.Length; i++)
		{
			particles[i].gameObject.SetActive(false);
		}

		// 반투명(빛 번짐 판 등) 렌더러도 끈다
		Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);

		for (int i = 0; i < renderers.Length; i++)
		{
			Material material = renderers[i].sharedMaterial;

			if (material != null && material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent)
			{
				renderers[i].enabled = false;
			}
		}

		TrailRenderer[] trails = clone.GetComponentsInChildren<TrailRenderer>(true);

		for (int i = 0; i < trails.Length; i++)
		{
			trails[i].enabled = false;
		}

		LensFlare[] flares = clone.GetComponentsInChildren<LensFlare>(true);

		for (int i = 0; i < flares.Length; i++)
		{
			flares[i].enabled = false;
		}

		Animator[] animators = clone.GetComponentsInChildren<Animator>(true);

		for (int i = 0; i < animators.Length; i++)
		{
			animators[i].fireEvents = false;
			animators[i].cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}
	}

	// 보이는 부품(메시)을 모두 감싸는 상자
	private static bool TryGetBounds(GameObject root, out Bounds bounds)
	{
		bounds = default;

		Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
		bool hasBounds = false;

		for (int i = 0; i < renderers.Length; i++)
		{
			if (!(renderers[i] is MeshRenderer || renderers[i] is SkinnedMeshRenderer) || !renderers[i].enabled)
			{
				continue;
			}

			if (!hasBounds)
			{
				bounds = renderers[i].bounds;
				hasBounds = true;
				continue;
			}

			bounds.Encapsulate(renderers[i].bounds);
		}

		return hasBounds;
	}
}
