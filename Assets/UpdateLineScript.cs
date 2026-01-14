using TMPro;
using UnityEngine;

public class QuantumWave3D : MonoBehaviour
{
    [Min(2)] public int resolution = 200;
    public float boxLength = 10f;
    [Min(1)] public int energyLevel = 1;
    public float amplitude = 1f;

    public LineRenderer waveLine;
    public LineRenderer probabilityLine;
    public TMPro.TMP_Text energyLabel;
    float[] probabilities;
    float totalProbability;
    public GameObject measurementPrefab;
    public float measurementY = -0.8f;

    public enum MeasurementMode
    {
        Statistical,
        Collapse
    }

    [Header("Measurement")]
    public MeasurementMode measurementMode = MeasurementMode.Statistical;
    [Header("Superposition")]
    public bool useSuperposition = true;
    public int n1 = 1;
    public int n2 = 2;
    public float weight1 = 0.7f;
    public float weight2 = 0.7f;
    public float omega1 = 2f;
    public float omega2 = 3.5f;
    public bool showInterference = false;
    public Transform measurementsParent;
    [Header("Collapse")]
    public bool isCollapsed = false;
    public int collapsedIndex = -1;
    public float collapseWidth = 0.08f;

    public GameObject stattext;
    public GameObject projtext;
    public TextMeshProUGUI interftext;
    public TextMeshProUGUI interftexton;
    public TextMeshProUGUI interftextoff;

    public void SetMeasurementMode(int modeIndex)
    {
        measurementMode = (MeasurementMode)modeIndex;
        if(measurementMode == MeasurementMode.Statistical)
        {
            stattext.SetActive(true);
            projtext.SetActive(false);
        }
        else
        {
            stattext.SetActive(false);
            projtext.SetActive(true);

        }
            ResetState();
    }
    public void Measure()
    {
        int index;

        if (measurementMode == MeasurementMode.Statistical)
        {
            // Every measurement is independent
            index = SampleIndex();
        }
        else // Collapse mode
        {
            if (!isCollapsed)
            {
                // First measurement collapses
                index = SampleIndex();
                collapsedIndex = index;
                isCollapsed = true;

                showInterference = false; // optional but pedagogically correct
            }
            else
            {
                // Repeated measurements give same result
                index = collapsedIndex;
            }
        }

        float t = index / (float)(resolution - 1);
        float x = t * boxLength - boxLength / 2f;

        Vector3 pos = new Vector3(x, measurementY, 0f);
        GameObject sphere = Instantiate(measurementPrefab, pos, Quaternion.identity, measurementsParent);

        Renderer r = sphere.GetComponent<Renderer>();
        Material mat = new Material(r.material);
        r.material = mat;

        Color randomColor = Random.ColorHSV(0f, 1f, 0.8f, 1f, 0.8f, 1f);
        mat.SetColor("_EmissionColor", randomColor * 2f);
        mat.EnableKeyword("_EMISSION");
    }



    void Awake()
    {
        ApplyResolution();
    }


    void OnValidate()
    {
        // Keeps it correct when you change values in the Inspector
        ApplyResolution();
    }
    public void ClearMeasurements()
    {
        for (int i = measurementsParent.childCount - 1; i >= 0; i--)
        {
            Destroy(measurementsParent.GetChild(i).gameObject);
        }
    }


    void ComputeProbability()
    {
        probabilities = new float[resolution];
        totalProbability = 0f;

        for (int i = 0; i < resolution; i++)
        {
            float tNorm = i / (float)(resolution - 1);
            float probability = 0f;

            // Single stationary state (NO interference)
            if (!showInterference)
            {
                float spatialPsi = Mathf.Sin(energyLevel * Mathf.PI * tNorm);
                float phase = Mathf.Cos(omega1 * Time.time);

                float psi = spatialPsi * phase;
                 probability = spatialPsi * spatialPsi;

                // use psi & probability
            }
            else
            {
                // Superposition (INTERFERENCE)
                float psi1 = Mathf.Sin(n1 * Mathf.PI * tNorm);
                float psi2 = Mathf.Sin(n2 * Mathf.PI * tNorm);

                float psi =
                    weight1 * psi1 * Mathf.Cos(omega1 * Time.time) +
                    weight2 * psi2 * Mathf.Cos(omega2 * Time.time);

                 probability = psi * psi;

                
            }
            probabilities[i] = probability;
            totalProbability += probability;
        }
    }

    void Update()
    {
        if (waveLine == null || probabilityLine == null) return;
        Draw();
    }
    public void ToggleInterference()
    {
        showInterference = !showInterference;
        if (showInterference)
        {
            interftext.text = "Superposition On";
            interftextoff.gameObject.SetActive(false);
            interftexton.gameObject.SetActive(true);

        }
        else
        {
            interftext.text = "Superposition Off";
            interftextoff.gameObject.SetActive(true);
            interftexton.gameObject.SetActive(false);
        }
    }
    void ApplyResolution()
    {
        if (resolution < 2) resolution = 2;

        // Allocate probability array
        probabilities = new float[resolution];

        if (waveLine != null)
        {
            waveLine.useWorldSpace = false;
            waveLine.positionCount = resolution;
        }

        if (probabilityLine != null)
        {
            probabilityLine.useWorldSpace = false;
            probabilityLine.positionCount = resolution;
        }
    }
    

    public void SetEnergyLevel(float value)
    {
        energyLevel = Mathf.Max(1, Mathf.RoundToInt(value));
       // ComputeProbability();
        if (energyLabel != null)
            energyLabel.text = $"Energy Level (n = {energyLevel})";
    }
    int SampleIndex()
    {
        float r = Random.value * totalProbability;
        float cumulative = 0f;

        for (int i = 0; i < probabilities.Length; i++)
        {
            cumulative += probabilities[i];
            if (r <= cumulative)
                return i;
        }

        return probabilities.Length - 1;
    }
    public void ResetState()
    {
        isCollapsed = false;
        collapsedIndex = -1;
        ClearMeasurements();
    }

    void Draw()
    {
        float time = Time.time;
        totalProbability = 0f;

        for (int i = 0; i < resolution; i++)
        {
            float tNorm = i / (float)(resolution - 1);
            float x = tNorm * boxLength - boxLength / 2f;

            // ===== COLLAPSED STATE =====
            if (isCollapsed)
            {
                float x0 = collapsedIndex / (float)(resolution - 1);

                float dx = tNorm - x0;
                float probability = Mathf.Exp(-(dx * dx) / (collapseWidth * collapseWidth));
                float psi = Mathf.Sqrt(probability);

                waveLine.SetPosition(i, new Vector3(
                    x,
                    psi * amplitude,
                    0f
                ));

                probabilityLine.SetPosition(i, new Vector3(
                    x,
                    probability * amplitude * 0.5f,
                    0f
                ));

                probabilities[i] = probability;
                totalProbability += probability;
                continue;
            }

            // ===== NORMAL / INTERFERENCE STATE =====
            float psiValue;
            float probabilityValue;

            if (!showInterference)
            {
                float spatialPsi = Mathf.Sin(energyLevel * Mathf.PI * tNorm);
                float phase = Mathf.Cos(omega1 * time);

                psiValue = spatialPsi * phase;
                probabilityValue = spatialPsi * spatialPsi;
            }
            else
            {
                float psi1 = Mathf.Sin(n1 * Mathf.PI * tNorm);
                float psi2 = Mathf.Sin(n2 * Mathf.PI * tNorm);

                psiValue =
                    weight1 * psi1 * Mathf.Cos(omega1 * time) +
                    weight2 * psi2 * Mathf.Cos(omega2 * time);

                probabilityValue = psiValue * psiValue;
            }

            waveLine.SetPosition(i, new Vector3(
                x,
                psiValue * amplitude,
                0f
            ));

            probabilityLine.SetPosition(i, new Vector3(
                x,
                probabilityValue * amplitude * 0.5f,
                0f
            ));

            probabilities[i] = probabilityValue;
            totalProbability += probabilityValue;
        }
    }



}
