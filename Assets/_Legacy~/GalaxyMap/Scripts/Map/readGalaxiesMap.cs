using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class readGalaxiesMap : MonoBehaviour
{
    public TextAsset galaxyData; // Assign your JSON file here via the Unity Inspector
    public List<GalaxyInfo> galaxies = new List<GalaxyInfo>();
    public GameObject galaxiesPrefab;
    public GameObject GoupGalaxies;
    public GameObject InsideGoupGalaxies;
    private GameObject _SphereStarInstan;
    public MapControl mapControl;
    public bool _IsRead;
    public bool _MapOpen = true;
    public GameObject _None;
    public Material _LineMaterial;

    [Header("Enviroment Parameter")]
    public float Planet_radius_base = 10f;

    private void Start()
    {
        // Fallback: these must be scene objects; if empty or pointing at a prefab asset, make scene containers.
        if (GoupGalaxies == null || !GoupGalaxies.scene.IsValid()) GoupGalaxies = new GameObject("GoupGalaxies");
        if (InsideGoupGalaxies == null || !InsideGoupGalaxies.scene.IsValid()) { InsideGoupGalaxies = new GameObject("InsideGoupGalaxies"); InsideGoupGalaxies.SetActive(false); }
        ReadGalaxiesFile();
    }
    private void Update()
    {
        if (GoupGalaxies.transform.childCount != 0)
        {
            _IsRead = true;
        }
        else
        {
            _IsRead = false;
        }

        if (!_MapOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _MapOpen = true;
            InsideGoupGalaxies.SetActive(false);
        }


        GoupGalaxies.SetActive(_MapOpen);
    }

    void ReadGalaxiesFile()
    {
        if (galaxyData != null && !_IsRead)
        {
            string jsonString = galaxyData.text;
            galaxies = JsonConvert.DeserializeObject<List<GalaxyInfo>>(jsonString);

            foreach (GalaxyInfo galaxy in galaxies)
            {
                Vector3 position = new Vector3(galaxy.X, galaxy.Z, galaxy.Y);

                GameObject newGalaxy = Instantiate(galaxiesPrefab, position, Quaternion.identity);
                newGalaxy.name = galaxy.Name;

                newGalaxy.transform.SetParent(GoupGalaxies.transform);

                //Debug.Log($"Galaxy Name: {galaxy.Name}, Security Level: {galaxy.SecurityLevel}");
            }
        }
        else
        {
            //Debug.LogError("No JSON data assigned!");
        }
    }

    public void RemoveInsideGalaxies()
    {
        Destroy(_SphereStarInstan);
    }

    public void CreateInsideGalaxies(string galaxyName)
    {
        InsideGoupGalaxies.SetActive(true);

        Color color = Color.white;

        Gradient gradient = new Gradient();
        gradient.SetKeys(new GradientColorKey[] { new GradientColorKey(color, 0.0f), new GradientColorKey(color, 1.0f) },new GradientAlphaKey[] { new GradientAlphaKey(0.3f, 0.0f), new GradientAlphaKey(0.3f, 0.0f) });

        GalaxyInfo galaxy = galaxies.Find(g => g.Name == galaxyName);
        if (galaxy != null)
        {
            System.Random randomSeed = new System.Random(Convert.ToInt32(galaxy.Seed));

            _SphereStarInstan = Instantiate(_None, InsideGoupGalaxies.transform.position,Quaternion.identity);
            _SphereStarInstan.name = galaxy._Spheres.Name;
            _SphereStarInstan.AddComponent<planet>().isPlanet_ = planet.isPlanet.Yes;
            _SphereStarInstan.GetComponent<planet>().rotationSpeed = randomSeed.Next(1, 5);



            float scale_multipiler = randomSeed.Next(5, 15);
            _SphereStarInstan.transform.localScale += new Vector3(scale_multipiler, scale_multipiler, scale_multipiler);
            _SphereStarInstan.transform.SetParent(InsideGoupGalaxies.transform);

            float adjustedPlanetRadiusBase = Planet_radius_base * scale_multipiler;





            if (galaxy._Spheres._Planets.Count != 0)
            {
                for (int i = 0; i < galaxy._Spheres._Planets.Count; i++)
                {
                    string size_ = galaxy._Spheres._Planets[i].Size.ToString();
                    string[] sizeArray_ = null;
                    float _Planets_sizeMutipiler = 0;

                    if (size_.Contains("."))
                    {
                        sizeArray_ = size_.Split('.');
                        _Planets_sizeMutipiler = float.Parse($"1.{sizeArray_[0]}");
                    }
                    else
                    {
                        _Planets_sizeMutipiler = float.Parse($"1.{size_}");
                    }

                    float _Planets_Scale = 1 * _Planets_sizeMutipiler;

                    GameObject _Planets = Instantiate(_None, InsideGoupGalaxies.transform.position, Quaternion.identity);
                    _Planets.AddComponent<planet>().isPlanet_ = planet.isPlanet.Yes;
                    _Planets.GetComponent<planet>().rotationSpeed = randomSeed.Next(5,15);
                    _Planets.AddComponent<PlanetOrbit>().center_ = _SphereStarInstan.transform;
                    _Planets.GetComponent<PlanetOrbit>().orbitSpeed = (float)(randomSeed.NextDouble() * 0.001 + 0.01f);
                    _Planets.name = galaxy._Spheres._Planets[i].Name;
                    _Planets.transform.localScale += new Vector3(_Planets_Scale, _Planets_Scale, _Planets_Scale);


                    float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2);
                    float x = Mathf.Cos(angle) * adjustedPlanetRadiusBase * (i + 0.5f);
                    float z = Mathf.Sin(angle) * adjustedPlanetRadiusBase * (i + 0.5f);

                    _Planets.GetComponent<PlanetOrbit>().orbitRadius = adjustedPlanetRadiusBase * (i + 0.5f);

                    GameObject LineSolar = new GameObject($"LineSolr_{i}");
                    LineSolar.AddComponent<LineRenderer>().widthMultiplier = 0.03f;
                    LineSolar.GetComponent<LineRenderer>().colorGradient = gradient;
                    LineSolar.GetComponent<LineRenderer>().material = _LineMaterial;
                    CircleDrawer circleDrawer_ = LineSolar.AddComponent<CircleDrawer>();
                    circleDrawer_.center = _SphereStarInstan.transform;
                    circleDrawer_.radius = adjustedPlanetRadiusBase * (i + 0.5f);

                    LineSolar.transform.SetParent(_SphereStarInstan.transform);

                    Vector3 edgePosition = new Vector3(x, 0, z) + _SphereStarInstan.transform.position;
                    _Planets.transform.position = edgePosition;
                    _Planets.transform.SetParent(_SphereStarInstan.transform);

                    if (galaxy._Spheres._Planets[i]._Moons.Count != 0)
                    {
                        for (int d = 0; d < galaxy._Spheres._Planets[i]._Moons.Count; d++)
                        {
                            GameObject _Moons = Instantiate(_None, InsideGoupGalaxies.transform.position, Quaternion.identity);
                            _Moons.name = galaxy._Spheres._Planets[i]._Moons[d].Name;
                            _Moons.transform.position = _Planets.transform.position;
                            _Moons.transform.SetParent(_Planets.transform);

                        }
                    }

                    if (galaxy._Spheres._Planets[i]._Stations.Count != 0)
                    {
                        for (int d = 0; d < galaxy._Spheres._Planets[i]._Stations.Count; d++)
                        {
                            GameObject _Stations = Instantiate(_None, InsideGoupGalaxies.transform.position, Quaternion.identity);
                            _Stations.name = galaxy._Spheres._Planets[i]._Stations[d].Name;
                            _Stations.transform.position = _Planets.transform.position;
                            _Stations.transform.SetParent(_Planets.transform);
                        }
                    }
                }
            }

            for (int m = 0; m < galaxy._Spheres._MiningSites.Count; m++)
            {
                GameObject _MiningSites = Instantiate(_None, InsideGoupGalaxies.transform.position, Quaternion.identity);
                _MiningSites.name = galaxy._Spheres._MiningSites[m].Name;
                _MiningSites.transform.SetParent(_SphereStarInstan.transform);
            }

        }
        else
        {
            Debug.LogError("Galaxy not found: " + galaxyName);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        if (_SphereStarInstan != null)
        {
            Gizmos.DrawWireSphere(_SphereStarInstan.transform.position, Planet_radius_base);
        }
    }
}

public class GalaxyInfo
{
    public GalaxyInfo(int index, string name, string description, Vector3 position, string seed, float securityLevel)
    {
        Index = index;
        Name = name;
        Description = description;
        X = position.x;
        Y = position.y;
        Z = position.z;
        Seed = seed;
        SecurityLevel = securityLevel;
    }

    public int Index { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public string Seed { get; set; }
    public float SecurityLevel { get; set; }
    public Spheres _Spheres { get; set; }


}

public class Spheres
{
    public string Name { get; set; }
    public int Seed { get; set; }
    public List<Planets> _Planets { get; set; }
    public List<MiningSites> _MiningSites { get; set; }

}

public class Planets
{
    public int Index { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public float SecurityLevel { get; set; }
    public float LifeRate { get; set; }
    public string PlanetType { get; set; }
    public bool Ring { get; set; }
    public bool StationOnGround { get; set; }
    public float Size { get; set; }
    public int Seed { get; set; }
    public List<Moons> _Moons { get; set; }
    public List<Stations> _Stations { get; set; }
}

public class Moons
{
    public int Index { get; set; }
    public string Name { get; set; }
    public float Size { get; set; }
    public bool StationOnGround { get; set; }
    public int Seed { get; set; }
}

public class Stations
{
    public int Index { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int Size { get; set; }
    public int Factions { get; set; }
    public int Technology { get; set; }

}

public class MiningSites
{
    public int Index { get; set; }
    public string Name { get; set; }
    public float Size { get; set; }
    public int Seed { get; set; }

}

