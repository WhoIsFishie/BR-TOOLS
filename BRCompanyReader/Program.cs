using HtmlAgilityPack;
using Hydra.Model.BusinessReg;
using Newtonsoft.Json;
using System.Net;
using System.Text;

namespace BRCompanyReader
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string path = "PATH 2 FILES";
            //string path = AppDomain.CurrentDomain.BaseDirectory; // Replace with your directory path
            string[] txtFiles = Directory.GetFiles(path, "*.bsn.txt");

            List<string> htmlarray = new List<string>();

            List<Business_Registry_Data> business_Registry_Datas = new List<Business_Registry_Data>();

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
                            business_Registry_Datas.Add(ProcessHtml(decodedString));
                            //htmlarray.Add(decodedString);
                        }
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error: " + e.Message);
                }
            }

            var json = JsonConvert.SerializeObject(business_Registry_Datas, Formatting.Indented);

            File.WriteAllText("output.json", json);
        }

        public static Business_Registry_Data ProcessHtml(string html)
        {
            HtmlDocument doc = new HtmlDocument();

            doc.LoadHtml(html);

            var data = new Business_Registry_Data();

            var sectionNode = doc.DocumentNode.SelectSingleNode("//section[@class='parallax-window']");
            if (sectionNode != null)
            {
                var h1Node = sectionNode.SelectSingleNode(".//h1");
                data.Name = h1Node?.InnerText.Trim();
                var spanNode = sectionNode.SelectSingleNode(".//h1/span");
                data.Ref = spanNode?.InnerText.Trim();

                var divNode = sectionNode.SelectSingleNode(".//div[@class='col-md-8']");
                if (divNode != null)
                {
                    var addressNode = divNode.ChildNodes[3];
                    data.Address = WebUtility.HtmlDecode(addressNode?.InnerText.Trim());
                }

                var ownerNode = doc.DocumentNode.SelectSingleNode("//div[@class='form_title'][h3[contains(text(), 'Owner')]]/p");
                if (ownerNode != null)
                {
                    data.Owner = ownerNode.InnerText.Trim();
                }

                var managingDirectorNode = doc.DocumentNode.SelectSingleNode("//div[@class='form_title'][h3[contains(text(), 'Managing Director')]]/p");
                if (managingDirectorNode != null)
                {
                    data.ManagingDirector = managingDirectorNode.InnerText.Trim();
                }

                var typeNode = sectionNode.SelectSingleNode(".//div[@id='price_single_main']/div[1]");
                if (typeNode != null)
                {
                    var typeParts = typeNode.InnerText.Split('|');
                    data.Type = typeParts[0]?.Trim();
                }

                var classificationNode = sectionNode.SelectSingleNode(".//div[@id='price_single_main']/div[2]/text()[1]");
                if (classificationNode != null)
                {
                    var classificationParts = classificationNode.InnerText.Split(':');
                    data.Classification = classificationParts[1]?.Trim();
                }

                var classifiedDateNode = sectionNode.SelectSingleNode(".//div[@id='price_single_main']/div[2]/text()[2]");
                if (classifiedDateNode != null)
                {
                    var classifiedDateParts = classifiedDateNode.InnerText.Split(':');
                    if (DateTime.TryParse(classifiedDateParts[1]?.Trim(), out DateTime classifiedDate))
                        data.Classified_Date = classifiedDate;
                }
            }



            var _main = doc.DocumentNode.Descendants("div").Where(x => x.GetAttributeValue("class", "").Contains("col-lg-12 add_bottom_15")).FirstOrDefault();



            var tableNode = doc.DocumentNode.SelectSingleNode("//table[@id='homepage-board-directors-list']");
            if (tableNode != null)
            {
                var rows = tableNode.SelectNodes(".//tbody/tr");
                if (rows != null)
                {
                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes(".//td");
                        if (cells != null && cells.Count >= 2)
                        {
                            var name = cells[0].InnerText.Trim();
                            var appointedDateText = cells[1].InnerText.Trim();
                            if (DateTime.TryParse(appointedDateText, out DateTime appointedDate))
                            {
                                var directorData = new Board_Directors
                                {
                                    Name = name,
                                    Appointed_Date = appointedDate
                                };
                                data.Directors.Add(directorData);
                            }
                        }
                    }
                }
            }

            tableNode = doc.DocumentNode.SelectSingleNode("//table[@id='homepage-shareholders-list']");
            if (tableNode != null)
            {
                var rows = tableNode.SelectNodes(".//tbody/tr");
                if (rows != null)
                {
                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes(".//td");
                        if (cells != null && cells.Count >= 2)
                        {
                            var name = cells[0].InnerText.Trim();
                            var joinDateText = cells[1].InnerText.Trim();
                            if (DateTime.TryParse(joinDateText, out DateTime joinDate))
                            {
                                var shareholderData = new Shareholder
                                {
                                    Name = name,
                                    Join_Date = joinDate
                                };
                                data.Shareholders.Add(shareholderData);
                            }
                        }
                    }
                }
            }

            tableNode = doc.DocumentNode.SelectSingleNode("//table[@id='homepage-bn-list']");
            if (tableNode != null)
            {
                var rows = tableNode.SelectNodes(".//tbody/tr");
                if (rows != null)
                {
                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes(".//td");
                        if (cells != null && cells.Count >= 2)
                        {
                            var name = cells[0].InnerText.Trim();
                            var number = cells[1].InnerText.Trim();
                            var bnData = new Business_Name
                            {
                                Name = name,
                                Number = number
                            };
                            data.Business_Names.Add(bnData);
                        }
                    }
                }
            }


            tableNode = doc.DocumentNode.SelectSingleNode("//table[@id='homepage-permits-list']");
            if (tableNode != null)
            {
                var rows = tableNode.SelectNodes(".//tbody/tr");
                if (rows != null)
                {
                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes(".//td");
                        if (cells != null && cells.Count >= 6)
                        {
                            var number = cells[0].InnerText.Trim();
                            var name = cells[1].SelectSingleNode(".//span")?.InnerText.Trim();
                            var permitType = cells[2].InnerText.Trim();
                            var status = cells[3].InnerText.Trim();
                            var issuedDateText = cells[4].InnerText.Trim();
                            var expiryDateText = cells[5].SelectSingleNode(".//span")?.InnerText.Trim();

                            if (DateTime.TryParse(issuedDateText, out DateTime issuedDate))
                            {
                                DateTime? expiryDate = null;
                                if (!string.IsNullOrEmpty(expiryDateText) && DateTime.TryParse(expiryDateText, out DateTime tempExpiryDate))
                                {
                                    expiryDate = tempExpiryDate;
                                }

                                var permitData = new Permit
                                {
                                    Number = number,
                                    Name = name,
                                    PermitType = permitType,
                                    Status = status,
                                    IssuedDate = issuedDate,
                                    ExpiryDate = expiryDate
                                };
                                data.Permits.Add(permitData);
                            }
                        }
                    }
                }
            }

            if (data.Name == null)
            {
                //add fail safe method to return a new Business_Registry_Data obj 
                data = TryAlternativeParsingMethod(doc, data);
                if (data.Owner == null)
                {
                    Console.Beep();
                }

            }


            Console.WriteLine();
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"------------------------------{data.Name}------------------------------");
            Console.ResetColor();
            Console.WriteLine($"Name: {data.Name}");
            Console.WriteLine($"Owner: {data.Owner}");
            Console.WriteLine($"Managing Director: {data.ManagingDirector}");
            Console.WriteLine($"Ref: {data.Ref}");
            Console.WriteLine($"Address: {data.Address}");
            Console.WriteLine($"Type: {data.Type}");
            Console.WriteLine($"Classification: {data.Classification.Replace("  ", "").Trim()}");
            Console.WriteLine($"Classified Date: {data.Classified_Date}");
            if (data.Directors.Count != 0)
                Console.WriteLine("------------------------------Directors------------------------------");
            foreach (var directorData in data.Directors)
            {
                Console.WriteLine($"Name: {directorData.Name}");
                Console.WriteLine($"Appointed Date: {directorData.Appointed_Date}");
            }

            if (data.Shareholders.Count != 0)
                Console.WriteLine("------------------------------Shareholders------------------------------");
            foreach (var shareholderData in data.Shareholders)
            {
                Console.WriteLine($"Name: {shareholderData.Name}");
                Console.WriteLine($"Join Date: {shareholderData.Join_Date}");
            }

            if (data.Business_Names.Count != 0)
                Console.WriteLine("------------------------------Business_Names------------------------------");
            foreach (var bnData in data.Business_Names)
            {
                Console.WriteLine($"Name: {bnData.Name} / {bnData.Number}");
            }

            if (data.Permits.Count != 0)
                Console.WriteLine("------------------------------Permits------------------------------");

            foreach (var permitData in data.Permits)
            {
                Console.WriteLine($"{permitData.Name} / {permitData.Number} / {permitData.PermitType}");
                Console.WriteLine($"Status: {permitData.Status}");
                Console.WriteLine($"Issued Date: {permitData.IssuedDate}");
                Console.WriteLine($"Expiry Date: {permitData.ExpiryDate}");
            }

            return data;
        }

        private static Business_Registry_Data TryAlternativeParsingMethod(HtmlDocument doc, Business_Registry_Data existingData)
        {
            try
            {
                var businessBannerNode = doc.DocumentNode.SelectSingleNode("//div[@class='businessRegistryBanner']");
                if (businessBannerNode != null)
                {
                    var nameNode = businessBannerNode.SelectSingleNode(".//h1[@class='name']");
                    if (nameNode != null)
                    {
                        var nameText = nameNode.InnerText;
                        var spanNode = nameNode.SelectSingleNode(".//span");
                        if (spanNode != null)
                        {
                            existingData.Name = nameText.Replace(spanNode.InnerText, "").Trim();
                            existingData.Type = spanNode.InnerText.Trim('[', ']', ' ');
                        }
                        else
                        {
                            existingData.Name = nameText.Trim();
                        }
                    }

                    var addressNode = businessBannerNode.SelectSingleNode(".//p[@class='address']");
                    if (addressNode != null)
                    {
                        existingData.Address = WebUtility.HtmlDecode(addressNode.InnerText.Trim());
                    }

                    var numberNodes = businessBannerNode.SelectNodes(".//p[@class='number']");
                    if (numberNodes != null && numberNodes.Count > 0)
                    {
                        var firstNumber = numberNodes[0].InnerText.Trim();
                        var parts = firstNumber.Split('∙');
                        if (parts.Length > 0)
                        {
                            existingData.Ref = parts[0].Trim();
                        }
                    }

                    //FIXED 
                    var smeNode = businessBannerNode.SelectSingleNode(".//p[@class='smeClassification']");
                    if (smeNode != null)
                    {
                        var smeText = smeNode.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(smeText) && smeText.StartsWith("SME Classification:"))
                        {
                            existingData.Classification = smeText.Replace("SME Classification:", "").Trim();
                        }

                        var dateSpan = smeNode.SelectSingleNode(".//span");
                        if (dateSpan != null)
                        {
                            var dateText = dateSpan.InnerText?.Trim();
                            if (!string.IsNullOrEmpty(dateText) && dateText.StartsWith("Classified date:"))
                            {
                                var dateValue = dateText.Replace("Classified date:", "").Trim();
                                if (DateTime.TryParse(dateValue, out DateTime classifiedDate))
                                {
                                    existingData.Classified_Date = classifiedDate;
                                }
                            }
                        }
                    }

                    var managingDirectorNode = doc.DocumentNode.SelectSingleNode("//div[@class='form_title']//h3[contains(., 'Managing Director')]/following-sibling::p");
                    if (managingDirectorNode != null)
                    {
                        existingData.ManagingDirector = managingDirectorNode.InnerText?.Trim();
                    }

                    var ownerNode = doc.DocumentNode.SelectSingleNode("//div[@class='form_title']//h3[contains(., 'Owner')]/following-sibling::p");
                    if (ownerNode != null)
                    {
                        existingData.Owner = ownerNode.InnerText?.Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Alternative parsing method failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                Console.WriteLine($"Alternative parsing method failed: {ex.Message}");
            }

            return existingData;
        }
    }
}