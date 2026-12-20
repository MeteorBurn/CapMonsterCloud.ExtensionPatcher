using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Google.Protobuf;
using CrxFile;

namespace ChromeExtensionModifier
{
    class Program
    {
        private const string EXTENSION_ID = "pabjfbciaedomjjfelfafejkppknjleh";
        private const string CHROME_WEB_STORE_URL = "https://clients2.google.com/service/update2/crx?response=redirect&prodversion=90.0&acceptformat=crx3&x=id%3D{0}%26installsource%3Dondemand%26uc";
        private static string _apiKey = "";
        
        private static readonly byte[] CRX_FILE_HEADER_MAGIC = { 0x43, 0x72, 0x32, 0x34 };
        private static readonly byte[] VERSION = BitConverter.GetBytes((uint)3);
        private static readonly byte[] SIGNATURE_CONTEXT = System.Text.Encoding.UTF8.GetBytes("CRX3 SignedData\0");
        private const int FILE_BUFFER_LENGTH = 4096;

        static void WriteSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        static void WriteError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        static void CleanupWorkDir(string workDir)
        {
            try
            {
                if (Directory.Exists(workDir))
                {
#if DEBUG
                    Console.WriteLine("[*] Удаление временных файлов...");
#endif
                    Directory.Delete(workDir, true);
#if DEBUG
                    Console.WriteLine($"[*] Временная директория удалена: {workDir}");
#endif
                }
            }
            catch
            {
                // Игнорируем ошибки при удалении
            }
        }

        static void Main(string[] args)
        {
            string workDir = Path.Combine(Directory.GetCurrentDirectory(), $"chrome_ext_{Guid.NewGuid()}");
            
            try
            {
                string outputCrx = Path.Combine(Directory.GetCurrentDirectory(), $"{EXTENSION_ID}.crx");
                
                Directory.CreateDirectory(workDir);

                bool hasKeyArgument = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]);
                string versionCheckPath = Path.Combine(workDir, "version_check");

                if (File.Exists(outputCrx))
                {
                    FileInfo existingFile = new FileInfo(outputCrx);
                    
                    if (existingFile.Length == 0)
                    {
                        Console.WriteLine("[*] Существующий .crx файл пустой, будет выполнена повторная загрузка");
                    }
                    else
                    {
#if DEBUG
                        Console.WriteLine($"[*] Найден существующий .crx файл ({existingFile.Length} байт)");
#else
                        Console.WriteLine($"[*] Найден существующий .crx файл");
#endif
                        string existingVersion = GetExtensionVersionFromCrx(outputCrx, workDir);
                        if (existingVersion != null)
                        {
                            Console.WriteLine($"[*] Текущая версия: {existingVersion}");

                            string latestVersion = GetLatestExtensionVersion(workDir);
                            Console.WriteLine($"[*] Последняя версия: {latestVersion}");

                            if (CompareVersions(existingVersion, latestVersion) >= 0)
                            {
                                if (!hasKeyArgument || args[0] == GetClientKeyFromExtracted(versionCheckPath))
                                {
                                    WriteSuccess("[*] Расширение актуально, обновление не требуется.");
                                    CleanupWorkDir(workDir);
                                    Console.WriteLine("\nНажмите любую клавишу для выхода...");
                                    Console.ReadKey();
                                    return;
                                }

                                Console.WriteLine("[*] API ключ изменён, расширение будет пересобрано");
                            }
                            else
                            {
                                Console.WriteLine("[*] Доступна новая версия, выполняется обновление...");
                            }
                        }
                    }
                }

                if (hasKeyArgument)
                {
                    _apiKey = args[0];
#if DEBUG
                    Console.WriteLine($"[*] Используется API ключ из аргумента командной строки");
#endif
                }
                else
                {
                    string existingKey = GetClientKeyFromExtracted(versionCheckPath);
                    _apiKey = string.IsNullOrWhiteSpace(existingKey) ? PromptNewApiKey() : ChooseApiKey(existingKey);
                }

                if (string.IsNullOrWhiteSpace(_apiKey))
                {
                    WriteError("[-] Ошибка: API ключ не может быть пустым");
                    CleanupWorkDir(workDir);
                    Console.WriteLine("\nНажмите любую клавишу для выхода...");
                    Console.ReadKey();
                    return;
                }

#if DEBUG
                Console.WriteLine($"[*] API ключ: {_apiKey}");
#endif

                string crxPath = DownloadExtension(workDir);
                Console.WriteLine($"[+] Расширение загружено");

                string extractedPath = Path.Combine(workDir, "extracted");
                ExtractExtension(crxPath, extractedPath);
                Console.WriteLine($"[+] Расширение распаковано");

                ModifyDefaultSettings(extractedPath);
                Console.WriteLine($"[+] API ключ установлен");

                string newCrxPath = PackageExtensionAsCrx(extractedPath, workDir, outputCrx);
                Console.WriteLine($"[+] Расширение упаковано как .crx");

                CleanupWorkDir(workDir);
                WriteSuccess("[*] Операция успешно завершена!");
                WriteSuccess($"[*] Итоговый .crx файл: {outputCrx}");

                Console.WriteLine("\nНажмите любую клавишу для выхода...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                WriteError($"[-] Ошибка: {ex.Message}");
#if DEBUG
                WriteError($"[-] Стек вызовов: {ex.StackTrace}");
#endif
                CleanupWorkDir(workDir);
                Console.WriteLine("\nНажмите любую клавишу для выхода...");
                Console.ReadKey();
            }
        }

        static string GetExtensionVersionFromCrx(string crxPath, string workDir)
        {
            try
            {
                string tempExtractPath = Path.Combine(workDir, "version_check");
                ExtractExtension(crxPath, tempExtractPath);
                
                string manifestPath = Path.Combine(tempExtractPath, "manifest.json");
                if (File.Exists(manifestPath))
                {
                    string manifestContent = File.ReadAllText(manifestPath);
                    JObject manifest = JObject.Parse(manifestContent);
                    return manifest["version"]?.ToString();
                }
                
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] Предупреждение: Не удалось прочитать версию из существующего .crx: {ex.Message}");
                return null;
            }
        }

        static string GetClientKeyFromExtracted(string extractedPath)
        {
            try
            {
                string settingsPath = Path.Combine(extractedPath, "defaultSettings.json");
                if (!File.Exists(settingsPath))
                {
                    return null;
                }

                JObject settings = JObject.Parse(File.ReadAllText(settingsPath));
                return settings["clientKey"]?.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] Предупреждение: Не удалось прочитать API ключ из существующего .crx: {ex.Message}");
                return null;
            }
        }

        static string ChooseApiKey(string existingKey)
        {
#if DEBUG
            Console.WriteLine($"[*] Найден API ключ в существующем расширении: {existingKey}");
#else
            Console.WriteLine($"[*] Найден API ключ в существующем расширении: {MaskKey(existingKey)}");
#endif
            Console.WriteLine("    1 - использовать существующий ключ");
            Console.WriteLine("    2 - ввести новый ключ");

            while (true)
            {
                Console.Write("Выберите вариант [1]: ");
                string choice = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(choice) || choice == "1")
                {
                    return existingKey;
                }

                if (choice == "2")
                {
                    return PromptNewApiKey();
                }
            }
        }

        static string PromptNewApiKey()
        {
            Console.Write("Введите CapMonsterCloud.ExtensionPatcher API ключ: ");
            return Console.ReadLine()?.Trim();
        }

        static string MaskKey(string key)
        {
            if (key.Length <= 8)
            {
                return new string('*', key.Length);
            }

            return key.Substring(0, 4) + new string('*', key.Length - 8) + key.Substring(key.Length - 4);
        }

        static string GetLatestExtensionVersion(string workDir)
        {
            try
            {
                string tempCrxPath = DownloadExtension(workDir);
                string tempExtractPath = Path.Combine(workDir, "latest_version_check");
                ExtractExtension(tempCrxPath, tempExtractPath);

                string manifestPath = Path.Combine(tempExtractPath, "manifest.json");
                string version = JObject.Parse(File.ReadAllText(manifestPath))["version"]?.ToString();
                if (string.IsNullOrWhiteSpace(version))
                {
                    throw new InvalidDataException("В manifest.json отсутствует версия расширения.");
                }

                return version;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Не удалось получить последнюю версию: {ex.Message}", ex);
            }
        }

        static int CompareVersions(string version1, string version2)
        {
            if (string.IsNullOrEmpty(version1)) return -1;
            if (string.IsNullOrEmpty(version2)) return 1;
            
            string[] parts1 = version1.Split('.');
            string[] parts2 = version2.Split('.');
            
            int maxLength = Math.Max(parts1.Length, parts2.Length);
            
            for (int i = 0; i < maxLength; i++)
            {
                int v1 = i < parts1.Length ? int.Parse(parts1[i]) : 0;
                int v2 = i < parts2.Length ? int.Parse(parts2[i]) : 0;
                
                if (v1 > v2) return 1;
                if (v1 < v2) return -1;
            }
            
            return 0;
        }

        static string DownloadExtension(string workDir)
        {
            Console.WriteLine($"[*] Загрузка расширения {EXTENSION_ID}...");
            
            string url = string.Format(CHROME_WEB_STORE_URL, EXTENSION_ID);
            string crxPath = Path.Combine(workDir, $"{EXTENSION_ID}.crx");

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            using (WebClient client = new WebClient())
            {
                client.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36");
                client.Headers.Add("Accept", "*/*");
                client.Headers.Add("Accept-Language", "en-US,en;q=0.9");
                
                try
                {
                    client.DownloadFile(url, crxPath);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка загрузки: {ex.Message}");
                }
            }

            if (!File.Exists(crxPath))
            {
                throw new Exception("Не удалось сохранить загруженное расширение");
            }

            long fileSize = new FileInfo(crxPath).Length;
#if DEBUG
            Console.WriteLine($"[*] Размер загруженного файла: {fileSize} байт");
#endif

            if (fileSize < 1000)
            {
                try
                {
                    string content = File.ReadAllText(crxPath);
                    throw new Exception($"Загруженный файл слишком мал ({fileSize} байт). Возможно, это страница ошибки. Содержимое: {content.Substring(0, Math.Min(300, content.Length))}");
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка проверки размера файла: {ex.Message}");
                }
            }

            return crxPath;
        }

        static void ExtractExtension(string crxPath, string extractPath)
        {
#if DEBUG
            Console.WriteLine($"[*] Распаковка файлов расширения...");
#endif
            
            if (Directory.Exists(extractPath))
            {
                Directory.Delete(extractPath, true);
            }

            try
            {
                using (FileStream fs = File.OpenRead(crxPath))
                {
                    byte[] header = new byte[4];
                    fs.Read(header, 0, 4);

                    string magic = System.Text.Encoding.ASCII.GetString(header);
                    
                    if (magic == "Cr24")
                    {
#if DEBUG
                        Console.WriteLine("[*] Обнаружен заголовок формата CRX3 (Cr24)");
#endif
                        
                        byte[] versionBytes = new byte[4];
                        fs.Read(versionBytes, 0, 4);
                        
                        byte[] headerSizeBytes = new byte[4];
                        fs.Read(headerSizeBytes, 0, 4);
                        uint headerSize = BitConverter.ToUInt32(headerSizeBytes, 0);
                        
#if DEBUG
                        Console.WriteLine($"[*] Размер заголовка CRX3: {headerSize} байт");
#endif
                        
                        long zipStartPos = 12 + headerSize;
#if DEBUG
                        Console.WriteLine($"[*] ZIP данные начинаются с позиции: {zipStartPos}");
#endif

                        string tempZipPath = Path.Combine(Path.GetDirectoryName(crxPath), "temp_extract.zip");
                        using (FileStream zipOutput = File.Create(tempZipPath))
                        {
                            fs.Seek(zipStartPos, SeekOrigin.Begin);
                            fs.CopyTo(zipOutput);
                        }

                        ZipFile.ExtractToDirectory(tempZipPath, extractPath);
                        File.Delete(tempZipPath);
                    }
                    else if (header[0] == 0x50 && header[1] == 0x4B)
                    {
#if DEBUG
                        Console.WriteLine("[*] Файл уже в формате ZIP");
#endif
                        ZipFile.ExtractToDirectory(crxPath, extractPath);
                    }
                    else
                    {
                        throw new Exception($"Неизвестный формат файла. Сигнатура: {BitConverter.ToString(header)}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Не удалось распаковать расширение: {ex.Message}");
            }

            if (!Directory.Exists(extractPath) || Directory.GetFiles(extractPath).Length == 0)
            {
                throw new Exception("Не удалось распаковать расширение - директория пустая");
            }
        }

        static void ModifyDefaultSettings(string extractedPath)
        {
#if DEBUG
            Console.WriteLine($"[*] Изменение defaultSettings.json...");
#endif
            
            string settingsPath = Path.Combine(extractedPath, "defaultSettings.json");

            if (!File.Exists(settingsPath))
            {
                Console.WriteLine("[!] Предупреждение: defaultSettings.json не найден в расширении. Создаётся новый.");
                JObject newSettings = new JObject();
                newSettings["clientKey"] = _apiKey;
                File.WriteAllText(settingsPath, newSettings.ToString(Newtonsoft.Json.Formatting.Indented));
                return;
            }

            try
            {
                string jsonContent = File.ReadAllText(settingsPath);
                JObject jsonObject = JObject.Parse(jsonContent);
                
                jsonObject["clientKey"] = _apiKey;
                
                File.WriteAllText(settingsPath, jsonObject.ToString(Newtonsoft.Json.Formatting.Indented));
#if DEBUG
                Console.WriteLine("[*] JSON успешно обновлён с помощью JObject");
#endif
            }
            catch (Exception ex)
            {
#if DEBUG
                Console.WriteLine($"[!] Предупреждение: Не удалось разобрать JSON с помощью JObject: {ex.Message}. Попытка замены через regex...");
#endif
                
                string jsonContent = File.ReadAllText(settingsPath);
                string updatedContent = System.Text.RegularExpressions.Regex.Replace(
                    jsonContent,
                    "\"clientKey\"\\s*:\\s*\"[^\"]*\"",
                    $"\"clientKey\": \"{_apiKey}\""
                );
                
                if (!updatedContent.Contains($"\"clientKey\": \"{_apiKey}\""))
                {
                    if (jsonContent.TrimEnd().EndsWith("}"))
                    {
                        updatedContent = jsonContent.TrimEnd().TrimEnd('}') + $",\n    \"clientKey\": \"{_apiKey}\"\n" + "}";
                    }
                    else
                    {
                        updatedContent = jsonContent + $",\"clientKey\":\"{_apiKey}\"";
                    }
                }

                File.WriteAllText(settingsPath, updatedContent);
#if DEBUG
                Console.WriteLine("[*] JSON успешно обновлён с помощью regex");
#endif
            }
        }

        static string PackageExtensionAsCrx(string extractedPath, string workDir, string outputCrxPath)
        {
            Console.WriteLine($"[*] Упаковка расширения как CRX3...");

            byte[] zipData = CreateZipFromDirectory(extractedPath);
#if DEBUG
            Console.WriteLine($"[*] Созданы ZIP данные: {zipData.Length} байт");
#endif

            string pemPath = Path.Combine(workDir, $"{EXTENSION_ID}.pem");
            RSACryptoServiceProvider privateKey = LoadOrCreatePrivateKey(pemPath);
            
            byte[] publicKeyBytes = ExportPublicKey(privateKey);
#if DEBUG
            Console.WriteLine($"[*] Размер публичного ключа: {publicKeyBytes.Length} байт");
#endif

            byte[] signedHeaderData = CreateSignedHeaderData(publicKeyBytes);
#if DEBUG
            Console.WriteLine($"[*] Размер данных подписанного заголовка: {signedHeaderData.Length} байт");
#endif

            byte[] signature = SignData(signedHeaderData, zipData, privateKey);
#if DEBUG
            Console.WriteLine($"[*] Размер подписи: {signature.Length} байт");
#endif

            byte[] headerBytes = CreateHeader(publicKeyBytes, signature, signedHeaderData);
#if DEBUG
            Console.WriteLine($"[*] Размер заголовка CRX: {headerBytes.Length} байт");
#endif

            SaveCrxFile(headerBytes, zipData, outputCrxPath);

            return outputCrxPath;
        }

        static RSACryptoServiceProvider LoadOrCreatePrivateKey(string privateKeyPath)
        {
            if (File.Exists(privateKeyPath))
            {
#if DEBUG
                Console.WriteLine($"[*] Загрузка существующего приватного ключа: {privateKeyPath}");
#endif
                string pemContent = File.ReadAllText(privateKeyPath);
                return ImportPrivateKeyFromPem(pemContent);
            }

#if DEBUG
            Console.WriteLine($"[*] Генерация нового RSA ключа (2048 бит)...");
#endif
            RSACryptoServiceProvider newRsa = new RSACryptoServiceProvider(2048);
            
            string pem = ExportPrivateKeyToPem(newRsa);
            File.WriteAllText(privateKeyPath, pem);
#if DEBUG
            Console.WriteLine($"[*] Приватный ключ сохранён: {privateKeyPath}");
#endif
            
            return newRsa;
        }

        static RSACryptoServiceProvider ImportPrivateKeyFromPem(string pem)
        {
            pem = pem.Replace("-----BEGIN PRIVATE KEY-----", "");
            pem = pem.Replace("-----END PRIVATE KEY-----", "");
            pem = pem.Replace("-----BEGIN RSA PRIVATE KEY-----", "");
            pem = pem.Replace("-----END RSA PRIVATE KEY-----", "");
            pem = pem.Replace("\r", "").Replace("\n", "").Replace(" ", "");

            byte[] privateKeyBytes = Convert.FromBase64String(pem);
            
            RSACryptoServiceProvider rsa = new RSACryptoServiceProvider();
            rsa.ImportCspBlob(privateKeyBytes);
            
            return rsa;
        }

        static string ExportPrivateKeyToPem(RSACryptoServiceProvider rsa)
        {
            byte[] privateKeyBytes = rsa.ExportCspBlob(true);
            string base64 = Convert.ToBase64String(privateKeyBytes);
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("-----BEGIN RSA PRIVATE KEY-----");
            
            for (int i = 0; i < base64.Length; i += 64)
            {
                int length = Math.Min(64, base64.Length - i);
                sb.AppendLine(base64.Substring(i, length));
            }
            
            sb.AppendLine("-----END RSA PRIVATE KEY-----");
            return sb.ToString();
        }

        static byte[] ExportPublicKey(RSACryptoServiceProvider rsa)
        {
            RSAParameters rsaParams = rsa.ExportParameters(false);
            
            byte[] modulus = rsaParams.Modulus;
            byte[] exponent = rsaParams.Exponent;
            
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(ms))
            {
                writer.Write((byte)0x30);
                
                using (MemoryStream innerStream = new MemoryStream())
                using (BinaryWriter innerWriter = new BinaryWriter(innerStream))
                {
                    innerWriter.Write((byte)0x30);
                    innerWriter.Write((byte)0x0D);
                    innerWriter.Write((byte)0x06);
                    innerWriter.Write((byte)0x09);
                    innerWriter.Write(new byte[] { 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01 });
                    innerWriter.Write((byte)0x05);
                    innerWriter.Write((byte)0x00);
                    
                    innerWriter.Write((byte)0x03);
                    
                    using (MemoryStream bitStringStream = new MemoryStream())
                    using (BinaryWriter bitStringWriter = new BinaryWriter(bitStringStream))
                    {
                        bitStringWriter.Write((byte)0x00);
                        bitStringWriter.Write((byte)0x30);
                        
                        using (MemoryStream seqStream = new MemoryStream())
                        using (BinaryWriter seqWriter = new BinaryWriter(seqStream))
                        {
                            EncodeInteger(seqWriter, modulus);
                            EncodeInteger(seqWriter, exponent);
                            
                            byte[] seqBytes = seqStream.ToArray();
                            EncodeLength(bitStringWriter, seqBytes.Length);
                            bitStringWriter.Write(seqBytes);
                        }
                        
                        byte[] bitStringBytes = bitStringStream.ToArray();
                        EncodeLength(innerWriter, bitStringBytes.Length);
                        innerWriter.Write(bitStringBytes);
                    }
                    
                    byte[] innerBytes = innerStream.ToArray();
                    EncodeLength(writer, innerBytes.Length);
                    writer.Write(innerBytes);
                }
                
                return ms.ToArray();
            }
        }

        static void EncodeLength(BinaryWriter writer, int length)
        {
            if (length < 128)
            {
                writer.Write((byte)length);
            }
            else if (length <= 0xFF)
            {
                writer.Write((byte)0x81);
                writer.Write((byte)length);
            }
            else if (length <= 0xFFFF)
            {
                writer.Write((byte)0x82);
                writer.Write((byte)(length >> 8));
                writer.Write((byte)(length & 0xFF));
            }
            else
            {
                writer.Write((byte)0x83);
                writer.Write((byte)(length >> 16));
                writer.Write((byte)((length >> 8) & 0xFF));
                writer.Write((byte)(length & 0xFF));
            }
        }

        static void EncodeInteger(BinaryWriter writer, byte[] value)
        {
            writer.Write((byte)0x02);
            
            bool needsPadding = (value[0] & 0x80) != 0;
            int length = value.Length + (needsPadding ? 1 : 0);
            
            EncodeLength(writer, length);
            
            if (needsPadding)
            {
                writer.Write((byte)0x00);
            }
            
            writer.Write(value);
        }

        static byte[] CreateSignedHeaderData(byte[] publicKey)
        {
            byte[] crxId = GetCrxId(publicKey);
            
            SignedData signedData = new SignedData
            {
                CrxId = ByteString.CopyFrom(crxId)
            };
            
            return signedData.ToByteArray();
        }

        static byte[] GetCrxId(byte[] publicKey)
        {
            using (SHA256Managed sha256 = new SHA256Managed())
            {
                byte[] hash = sha256.ComputeHash(publicKey);
                byte[] crxId = new byte[16];
                Array.Copy(hash, 0, crxId, 0, 16);
                return crxId;
            }
        }

        static byte[] SignData(byte[] signedHeaderData, byte[] zipData, RSACryptoServiceProvider privateKey)
        {
            byte[] signedHeaderSize = BitConverter.GetBytes((uint)signedHeaderData.Length);
            
            using (SHA256Managed sha256 = new SHA256Managed())
            {
                sha256.TransformBlock(SIGNATURE_CONTEXT, 0, SIGNATURE_CONTEXT.Length, null, 0);
                sha256.TransformBlock(signedHeaderSize, 0, signedHeaderSize.Length, null, 0);
                sha256.TransformBlock(signedHeaderData, 0, signedHeaderData.Length, null, 0);
                
                for (int i = 0; i < zipData.Length; i += FILE_BUFFER_LENGTH)
                {
                    int blockSize = Math.Min(FILE_BUFFER_LENGTH, zipData.Length - i);
                    if (i + blockSize < zipData.Length)
                    {
                        sha256.TransformBlock(zipData, i, blockSize, null, 0);
                    }
                    else
                    {
                        sha256.TransformFinalBlock(zipData, i, blockSize);
                    }
                }
                
                byte[] hash = sha256.Hash;
                return privateKey.SignHash(hash, CryptoConfig.MapNameToOID("SHA256"));
            }
        }

        static byte[] CreateHeader(byte[] publicKey, byte[] signature, byte[] signedHeaderData)
        {
            AsymmetricKeyProof proof = new AsymmetricKeyProof
            {
                PublicKey = ByteString.CopyFrom(publicKey),
                Signature = ByteString.CopyFrom(signature)
            };
            
            CrxFileHeader header = new CrxFileHeader
            {
                SignedHeaderData = ByteString.CopyFrom(signedHeaderData)
            };
            header.Sha256WithRsa.Add(proof);
            
            return header.ToByteArray();
        }

        static void SaveCrxFile(byte[] headerBytes, byte[] zipData, string crxPath)
        {
            byte[] headerSize = BitConverter.GetBytes((uint)headerBytes.Length);
            
            using (FileStream fs = File.Create(crxPath))
            {
                fs.Write(CRX_FILE_HEADER_MAGIC, 0, CRX_FILE_HEADER_MAGIC.Length);
                fs.Write(VERSION, 0, VERSION.Length);
                fs.Write(headerSize, 0, headerSize.Length);
                fs.Write(headerBytes, 0, headerBytes.Length);
                fs.Write(zipData, 0, zipData.Length);
            }
            
#if DEBUG
            Console.WriteLine($"[*] CRX файл создан: {crxPath}");
            Console.WriteLine($"[*] Размер файла: {new FileInfo(crxPath).Length} байт");
#endif
        }

        static byte[] CreateZipFromDirectory(string directoryPath)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                using (ZipArchive archive = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    AddDirectoryToZip(archive, directoryPath, "");
                }
                return ms.ToArray();
            }
        }

        static void AddDirectoryToZip(ZipArchive archive, string sourcePath, string entryPrefix)
        {
            foreach (string file in Directory.GetFiles(sourcePath))
            {
                string entryName = entryPrefix + Path.GetFileName(file);
                archive.CreateEntryFromFile(file, entryName, CompressionLevel.Optimal);
            }
            
            foreach (string directory in Directory.GetDirectories(sourcePath))
            {
                string dirName = Path.GetFileName(directory);
                AddDirectoryToZip(archive, directory, entryPrefix + dirName + "/");
            }
        }
    }
}
