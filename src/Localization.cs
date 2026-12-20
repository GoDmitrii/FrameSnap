using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

static class L {
 public static readonly string[] Codes={"ru","en","de","es","uk"};
 public static readonly string[] Names={"Русский","English","Deutsch","Español","Українська"};
 static readonly Dictionary<string,string[]> translations=Read();
 public static string Language="ru";
 public static string Detect(string culture){string code=(culture??"").Split('-')[0].ToLowerInvariant();return Array.IndexOf(Codes,code)>=0?code:"en";}
 public static void Initialize(string choice){if(String.IsNullOrEmpty(choice))try{choice=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\FrameSnap","InstallLanguage",null) as string;}catch{}Language=String.IsNullOrEmpty(choice)?Detect(CultureInfo.CurrentUICulture.Name):Detect(choice);}
 static Dictionary<string,string[]> Read(){var result=new Dictionary<string,string[]>();using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("FrameSnap.Languages"))using(var reader=new StreamReader(stream,Encoding.UTF8)){string line;while((line=reader.ReadLine())!=null){if(line.Length==0)continue;var cells=line.Split('|');if(cells.Length!=5)throw new InvalidDataException("Invalid translation row");for(int i=0;i<cells.Length;i++)cells[i]=System.Text.RegularExpressions.Regex.Unescape(cells[i]);result.Add(cells[0],cells);}}return result;}
 public static string T(string source){string[] row;return translations.TryGetValue(source,out row)?row[Math.Max(0,Array.IndexOf(Codes,Language))]:source;}
}
