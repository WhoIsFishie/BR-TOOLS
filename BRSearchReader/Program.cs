using HtmlAgilityPack;
using Hydra.Model.BusinessReg;
using MongoDB.Bson;
using Newtonsoft.Json;
using System.Net;
using System.Text;

namespace BRSearchReader
{
    internal class Program
    {
        public static List<Business_Registry_URL> businesses = new List<Business_Registry_URL>();

        static void Main(string[] args)
        {
            string path = "PATH 2 FILES";
            //string path = AppDomain.CurrentDomain.BaseDirectory; // Replace with your directory path
            string[] txtFiles = Directory.GetFiles(path, "*.srch.txt");

            List<string> htmlarray = new List<string>();



            foreach (var item in txtFiles)
            {
                try
                {
                    using (StreamReader sr = new StreamReader(item))
                    {
                        string line;
                        while ((line = sr.ReadLine()) != null)
                        {
                            byte[] data = Convert.FromBase64String(line);
                            string decodedString = Encoding.UTF8.GetString(data);
                            htmlarray.Add(decodedString);
                        }
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error: " + e.Message);
                }
            }

            var duplicatesWithCounts = htmlarray
                .GroupBy(x => x)
                .Where(g => g.Count() > 1)
                .Select(g => new { Value = g.Key, Count = g.Count() })
                .ToList();

            foreach (var duplicate in duplicatesWithCounts)
            {
                Console.WriteLine($"Value: {duplicate.Value}, Count: {duplicate.Count}");
            }

            foreach (var item in htmlarray)
            {
                HtmlDocument htmlDocument = new HtmlDocument();


                string html = item;
                htmlDocument.LoadHtml(html);
                var divlist = htmlDocument.DocumentNode.Descendants("div").Where(d => d.GetAttributeValue("class", "")
                .Contains("col-lg-4 wow zoomIn")).ToList();

                foreach (var div in divlist)
                {

                    Business_Registry_URL _bussiness = new Business_Registry_URL();
                    _bussiness.Id = ObjectId.GenerateNewId();
                    var h3Tag = div.SelectSingleNode(".//h3[@title]");

                    if (h3Tag != null)
                    {
                        string titleValue = h3Tag.GetAttributeValue("title", "");
                        string decodedTitleValue = WebUtility.HtmlDecode(titleValue);
                        _bussiness.Name = decodedTitleValue;
                    }
                    else
                    {
                        Console.WriteLine("empty title");
                    }

                    var pTags = div.Descendants("p");

                    StringBuilder innerTextBuilder = new StringBuilder();

                    foreach (var pTag in pTags)
                    {
                        string innerText = pTag.InnerText.TrimEnd().TrimStart();

                        innerTextBuilder.Append(innerText + " ");
                    }

                    string allInnerText = WebUtility.HtmlDecode(innerTextBuilder.ToString());
                    _bussiness.Permit = allInnerText;

                    var aTag = div.SelectSingleNode(".//a");

                    if (aTag != null)
                    {
                        string hrefValue = aTag.GetAttributeValue("href", "");

                        _bussiness.URL = hrefValue;
                    }
                    else
                    {
                        Console.WriteLine("empty url");
                    }
                    businesses.Add(_bussiness);
                }

            }

            var duplicateURLs = businesses
                .GroupBy(x => x.URL)
                .Where(g => g.Count() > 1)
                .ToList();

            foreach (var group in duplicateURLs)
            {
                Console.WriteLine($"URL: {group.Key}, Count: {group.Count()}");
            }


            List<Business_Registry_URL> uniqueURLs = businesses
                .GroupBy(x => x.URL)
                .Select(g => g.First())
                .ToList();

            var json = JsonConvert.SerializeObject(uniqueURLs);

            File.WriteAllText("no_dupe_data.json", json);

            json = JsonConvert.SerializeObject(businesses);

            File.WriteAllText("full_data.json", json);

            Console.WriteLine(uniqueURLs.Count);
        }
    }
}