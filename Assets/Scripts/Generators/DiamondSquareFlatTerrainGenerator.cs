using TMPro;
using UnityEngine;
using static MathHelper;

public class DiamondSquareFlatTerrainGenerator : MonoBehaviour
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
        int size = (int)Mathf.Pow(2, Exponent) + 1;
        HeightMap = new float[size, size];
        Random.InitState(GeneratorController.Instance.Seed);
 
        //Initialise corners
        HeightMap[0, 0] = Random.Range(0, Height);
        HeightMap[0, size - 1] = Random.Range(0, Height);
        HeightMap[size - 1, 0] = Random.Range(0, Height);
        HeightMap[size - 1, size - 1] = Random.Range(0, Height);
        
        //Iteratively apply midpoint displacement
        int stepSize = size - 1;
        float jitterVal = BaseJitterVal;
        while (stepSize > 1)
        {
            int halfStep = stepSize / 2;
            
            //Do all the square steps
            for (int i = 0; i < size - 1; i += stepSize)
            {
                for (int j = 0; j < size - 1; j += stepSize)
                {
                    // Calculate center point as average of 4 corners + jitter
                    int centerI = i + halfStep;
                    int centerJ = j + halfStep;
            
                    //Set center
                    HeightMap[centerI, centerJ] = Average4(
                        HeightMap[i, j],
                        HeightMap[i, j + stepSize],
                        HeightMap[i + stepSize, j],
                        HeightMap[i + stepSize, j + stepSize]
                    ) + Jitter(0f, jitterVal);
                }
            }
            
            //Do all the diamond steps
            for (int i = 0; i < size - 1; i += stepSize)
            {
                for (int j = 0; j < size - 1; j += stepSize)
                {
                    // Calculate center point as average of 4 corners + jitter
                    int centerI = i + halfStep;
                    int centerJ = j + halfStep;
            
                    //Top edge
                    if (HeightMap[i, centerJ] == 0f)
                        HeightMap[i, centerJ] = CalculateEdge(i, centerJ, halfStep, size, jitterVal);

                    //Bottom edge
                    if (HeightMap[i + stepSize, centerJ] == 0f)
                        HeightMap[i + stepSize, centerJ] = CalculateEdge(i + stepSize, centerJ, halfStep, size, jitterVal);

                    //Left edge
                    if (HeightMap[centerI, j] == 0f)
                        HeightMap[centerI, j] = CalculateEdge(centerI, j, halfStep, size, jitterVal);

                    //Right edge
                    if (HeightMap[centerI, j + stepSize] == 0f)
                        HeightMap[centerI, j + stepSize] = CalculateEdge(centerI, j + stepSize, halfStep, size, jitterVal);

                }
            }
            
            jitterVal /= 2;
            stepSize /= 2;
        }
    }

    private void ApplyTerrainToMesh()
    {
        Mesh mesh = MeshUtilities.CreateMeshFromHeightMap(HeightMap, Width);
        MeshFilter.mesh = mesh;
    }

    private float CalculateEdge(int x, int y, int halfStep, int size, float jitterVal)
    {
        float edgeVal = 0f;
        size -= 1;
        //Handle cases where we are on the edge of the heightmap by only averaging the valid surrounding points
        if (x == 0)
        {
            edgeVal = Average3(HeightMap[0, y - halfStep], HeightMap[0, y + halfStep], HeightMap[halfStep, y]);
        }
        else if (x == size)
        { 
            edgeVal = Average3(HeightMap[x, y - halfStep], HeightMap[x, y + halfStep], HeightMap[x - halfStep, y]);   
        }
        else if (y == 0)
        {
            edgeVal = Average3(HeightMap[x - halfStep, 0], HeightMap[x + halfStep, 0], HeightMap[x, halfStep]);
        }
        else if (y == size)
        {
            edgeVal = Average3(HeightMap[x - halfStep, y], HeightMap[x + halfStep, y], HeightMap[x, y - halfStep]);
        }
        else
        {
            edgeVal = Average4(HeightMap[x - halfStep, y], HeightMap[x + halfStep, y], HeightMap[x, y - halfStep], HeightMap[x, y + halfStep]);
        }
        return edgeVal + Jitter(0f, jitterVal);
    }
}
