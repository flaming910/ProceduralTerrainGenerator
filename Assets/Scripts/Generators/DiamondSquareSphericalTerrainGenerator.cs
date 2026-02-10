using TMPro;
using UnityEngine;
using static MathHelper;

public class DiamondSquareSphericalTerrainGenerator : MonoBehaviour
{
      private float[,] HeightMap;
    [SerializeField] private int Exponent;
    [SerializeField] private float Height;
    [SerializeField] private float Width;
    [SerializeField] private float BaseJitterVal;
    [SerializeField] private MeshFilter MeshFilter;
    [SerializeField] private TMP_InputField ExponentInput;
    [SerializeField] private TMP_InputField HeightInput;
    [SerializeField] private TMP_InputField JitterInput;
    
    
    private float TimeAtStartOfGeneration;

    public void Generate(bool useParamPanel)
    {
        if (useParamPanel)
        {
            Exponent = ExponentInput.text != "" ? int.Parse(ExponentInput.text) : Exponent;
            Height = HeightInput.text != "" ? float.Parse(HeightInput.text) : Height;
            BaseJitterVal = JitterInput.text != "" ? float.Parse(JitterInput.text) : BaseJitterVal;
        }
        else
        {
            ExponentInput.text = Exponent.ToString();
            HeightInput.text = Height.ToString("F2");
            JitterInput.text = BaseJitterVal.ToString("F2");
        }
        TimeAtStartOfGeneration = Time.realtimeSinceStartup;
        UpdateTerrain();
        ApplyTerrainToMesh();
        GeneratorController.Instance.TimeToGenerate = Time.realtimeSinceStartup - TimeAtStartOfGeneration;
    }

    private void UpdateTerrain()
    {
        // Use power of 2 for tileable heightmap (no +1)
        int size = (int)Mathf.Pow(2, Exponent);
        HeightMap = new float[size, size];
        Random.InitState(GeneratorController.Instance.Seed);
        
        // Initialize single corner (will wrap around)
        HeightMap[0, 0] = Random.Range(0, Height);
        
        // Iteratively apply midpoint displacement with wrapping
        int stepSize = size;
        float jitterVal = BaseJitterVal;
        
        while (stepSize > 1)
        {
            int halfStep = stepSize / 2;
            
            // Diamond step: set center points
            for (int i = 0; i < size; i += stepSize)
            {
                for (int j = 0; j < size; j += stepSize)
                {
                    int centerI = i + halfStep;
                    int centerJ = j + halfStep;
                    
                    // Wrap coordinates for tiling
                    int nextI = (i + stepSize) % size;
                    int nextJ = (j + stepSize) % size;
                    
                    HeightMap[centerI, centerJ] = Average4(
                        HeightMap[i, j],
                        HeightMap[i, nextJ],
                        HeightMap[nextI, j],
                        HeightMap[nextI, nextJ]
                    ) + Jitter(0f, jitterVal);
                }
            }
            
            // Square step: set edge midpoints with wrapping
            for (int i = 0; i < size; i += stepSize)
            {
                for (int j = 0; j < size; j += stepSize)
                {
                    int centerI = i + halfStep;
                    int centerJ = j + halfStep;
                    int nextI = (i + stepSize) % size;
                    int nextJ = (j + stepSize) % size;
                    int prevI = (i - halfStep + size) % size;
                    int prevJ = (j - halfStep + size) % size;
                    
                    // Top edge midpoint (horizontal)
                    if (HeightMap[i, centerJ] == 0f)
                    {
                        HeightMap[i, centerJ] = Average4(
                            HeightMap[i, j],
                            HeightMap[i, nextJ],
                            HeightMap[prevI, centerJ],
                            HeightMap[centerI, centerJ]
                        ) + Jitter(0f, jitterVal);
                    }
                    
                    // Left edge midpoint (vertical)
                    if (HeightMap[centerI, j] == 0f)
                    {
                        HeightMap[centerI, j] = Average4(
                            HeightMap[i, j],
                            HeightMap[nextI, j],
                            HeightMap[centerI, prevJ],
                            HeightMap[centerI, centerJ]
                        ) + Jitter(0f, jitterVal);
                    }
                    
                    //Right edge
                    if (HeightMap[centerI, nextJ] == 0f)
                    {
                        HeightMap[centerI, nextJ] = Average4(
                            HeightMap[i, nextJ],
                            HeightMap[nextI, nextJ],
                            HeightMap[centerI, centerJ],
                            HeightMap[centerI, (nextJ + halfStep) % size]
                        ) + Jitter(0f, jitterVal);
                    }
                    
                    //Bottom edge
                    if (HeightMap[nextI, centerJ] == 0f)
                    {
                        HeightMap[nextI, centerJ] = Average4(
                            HeightMap[nextI, j],
                            HeightMap[nextI, nextJ],
                            HeightMap[centerI, centerJ],
                            HeightMap[(nextI + halfStep) % size, centerJ]
                        ) + Jitter(0f, jitterVal);
                    }
                }
            }
            
            jitterVal /= 2f;
            stepSize /= 2;
        }
    }

    private void ApplyTerrainToMesh()
    {
        Mesh mesh = MeshUtilities.CreateSphereFromHeightMap(HeightMap, Width);
        MeshFilter.mesh = mesh;
    }

}
