using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace ConsoleTest
{
    public class Program
    {
        internal struct CustomPlantSkinFromFile
        {
            public int Id { get; set; }
            public string PrefabName { get; set; }
            public string PreviewName { get; set; }
            public Dictionary<int, List<string>> BulletSkins { get; set; }
        }

        public static void Main(string[] args)
        {
            var strc = new CustomPlantSkinFromFile()
            {
                Id = 0,
                PrefabName = "TestName",
                PreviewName = "TestPName",
                BulletSkins = new()
                {
                    [111] = ["MyName"]
                }
            };

            var options = new JsonSerializerOptions()
            {
                WriteIndented = true
            };
            Console.WriteLine(JsonSerializer.Serialize(strc, options));
        }

    }
}