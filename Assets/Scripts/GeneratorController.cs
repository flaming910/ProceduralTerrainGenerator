using System;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public enum GeneratorType
{
    MidpointFlat,
    MidpointSpherical,
    DiamondFlat,
    DiamondSpherical,
    FFTFlat,
    FFTSpherical,
    MultifractalFlat,
    MultifractalSpherical
}

public class GeneratorController : MonoBehaviour
{
    private static GeneratorController _instance;

    public static GeneratorController Instance
    {
        get
        {
            if (_instance == null) print("GeneratorController is not in the scene");
            return _instance;
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            _instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    [SerializeField] private GameObject MidpointFlat;
    [SerializeField] private GameObject MidpointFlatParams;
    [SerializeField] private GameObject MidpointSpherical;
    [SerializeField] private GameObject MidpointSphericalParams;
    [SerializeField] private GameObject DiamondFlat;
    [SerializeField] private GameObject DiamondFlatParams;
    [SerializeField] private GameObject DiamondSpherical;
    [SerializeField] private GameObject DiamondSphericalParams;
    [SerializeField] private GameObject FFTFlat;
    [SerializeField] private GameObject FFTFlatParams;
    [SerializeField] private GameObject FFTSpherical;
    [SerializeField] private GameObject FFTSphericalParams;
    [SerializeField] private GameObject MultifractalFlat;
    [SerializeField] private GameObject MultifractalFlatParams;
    [SerializeField] private GameObject MultifractalSpherical;
    [SerializeField] private GameObject MultifractalSphericalParams;
    
    [SerializeField] private TMP_InputField SeedInputField;
    
    private GeneratorType CurrentGeneratorType;
    public int Seed;
    public float TimeToGenerate;

    private void SetVisibleGenerator(GeneratorType generatorType)
    {
        CurrentGeneratorType = generatorType;
        MidpointFlat.SetActive(generatorType == GeneratorType.MidpointFlat);
        MidpointFlatParams.SetActive(generatorType == GeneratorType.MidpointFlat);
        MidpointSpherical.SetActive(generatorType == GeneratorType.MidpointSpherical);
        MidpointSphericalParams.SetActive(generatorType == GeneratorType.MidpointSpherical);
        DiamondFlat.SetActive(generatorType == GeneratorType.DiamondFlat);
        DiamondFlatParams.SetActive(generatorType == GeneratorType.DiamondFlat);
        DiamondSpherical.SetActive(generatorType == GeneratorType.DiamondSpherical);
        DiamondSphericalParams.SetActive(generatorType == GeneratorType.DiamondSpherical);
        FFTFlat.SetActive(generatorType == GeneratorType.FFTFlat);
        FFTFlatParams.SetActive(generatorType == GeneratorType.FFTFlat);
        FFTSpherical.SetActive(generatorType == GeneratorType.FFTSpherical);
        FFTSphericalParams.SetActive(generatorType == GeneratorType.FFTSpherical);
        MultifractalFlat.SetActive(generatorType == GeneratorType.MultifractalFlat);
        MultifractalFlatParams.SetActive(generatorType == GeneratorType.MultifractalFlat);
        MultifractalSpherical.SetActive(generatorType == GeneratorType.MultifractalSpherical);
        MultifractalSphericalParams.SetActive(generatorType == GeneratorType.MultifractalSpherical);
        UpdateGenerator(false);
    }

    public void UpdateGenerator(bool useParamPanel)
    {
        switch (CurrentGeneratorType)
        {
            case GeneratorType.MidpointFlat:
                MidpointFlat.GetComponent<MidpointFlatTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.MidpointSpherical:
                MidpointSpherical.GetComponent<MidpointSphericalTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.DiamondFlat:
                DiamondFlat.GetComponent<DiamondSquareFlatTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.DiamondSpherical:
                DiamondSpherical.GetComponent<DiamondSquareSphericalTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.FFTFlat:
                FFTFlat.GetComponent<FFTTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.FFTSpherical:
                FFTSpherical.GetComponent<FFTTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.MultifractalFlat:
                MultifractalFlat.GetComponent<MultiFractalTerrainGenerator>().Generate(useParamPanel);
                break;
            case GeneratorType.MultifractalSpherical:
                MultifractalSpherical.GetComponent<MultiFractalTerrainGenerator>().Generate(useParamPanel);
                break;
        }
    }

    public void SetSeed(string seed)
    {
        Seed = Convert.ToInt32(seed);
    }
    
    public void RandomiseSeed()
    {
        SeedInputField.text = Random.Range(int.MinValue, int.MaxValue).ToString();
    }

    public void SetMidpointFlatVisible() => SetVisibleGenerator(GeneratorType.MidpointFlat);
    public void SetMidpointSphericalVisible() => SetVisibleGenerator(GeneratorType.MidpointSpherical);
    public void SetDiamondFlatVisible() => SetVisibleGenerator(GeneratorType.DiamondFlat);
    public void SetDiamondSphericalVisible() => SetVisibleGenerator(GeneratorType.DiamondSpherical);
    public void SetFFTFlatVisible() => SetVisibleGenerator(GeneratorType.FFTFlat);
    public void SetFFTSphericalVisible() => SetVisibleGenerator(GeneratorType.FFTSpherical);
    public void SetMultifractalFlatVisible() => SetVisibleGenerator(GeneratorType.MultifractalFlat);
    public void SetMultifractalSphericalVisible() => SetVisibleGenerator(GeneratorType.MultifractalSpherical);
    
    
}
