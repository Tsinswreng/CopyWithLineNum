/* 
寫個命令行工具 實現複製檔案時保留原始檔案的行號
命令行參數格式:  <file or dir> -i <including regExp> -e <excluding regExp>

-i 和 -e 非必選

File: proj/CopyWithLineNum/CopyWithLineNum.csproj
01: <Project Sdk="Microsoft.NET.Sdk">
02: 	<PropertyGroup>
03: 		<OutputType>Exe</OutputType>
04: 		<TargetFramework>net10.0</TargetFramework>
05: 		<ImplicitUsings>enable</ImplicitUsings>
06: 		<Nullable>enable</Nullable>
07: 	</PropertyGroup>
08: </Project>
09: 
10: 

File: 後面應該接絕對路徑
行號數字的位數要一樣。比如當前文件最大行號爲500的時候、第一行就要寫成"001:"
當前文件最大行號爲1000的時候、第一行就要寫成"0001:"

所有路徑 都以正斜槓分隔。

命令行參數 -i 和 -e 是在以正斜槓分隔的絕對路徑上面用正則表達式篩選。



 */


using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TextCopy;   // NuGet: TextCopy

namespace CopyWithLineNum
{
	internal class Program
	{
		private static int Main(string[] args)
		{
			if (args.Length == 0)
			{
				Console.Error.WriteLine(
					"用法: CopyWithLineNum <file-or-dir> [-i <includingRegExp>] [-e <excludingRegExp>]");
				return 1;
			}

			// 解析命令行
			string root = args[0];
			string? includePattern = null;
			string? excludePattern = null;

			for (int i = 1; i < args.Length; i++)
			{
				if (args[i] == "-i" && i + 1 < args.Length)
					includePattern = args[++i];
				else if (args[i] == "-e" && i + 1 < args.Length)
					excludePattern = args[++i];
			}

			Regex? includeRx = includePattern == null ? null : new Regex(includePattern);
			Regex? excludeRx = excludePattern == null ? null : new Regex(excludePattern);

			try
			{
				bool isDir = Directory.Exists(root);
				if (!isDir && !File.Exists(root))
				{
					Console.Error.WriteLine("路径不存在: " + root);
					return 1;
				}

				var files = new List<string>();
				if (isDir)
				{
					CollectFiles(root, files, includeRx, excludeRx);
				}
				else
				{
					if (ShouldProcess(root, includeRx, excludeRx))
						files.Add(Path.GetFullPath(root));
				}

				if (files.Count == 0)
				{
					Console.WriteLine("没有匹配的文件。");
					return 0;
				}

				var sb = new StringBuilder();
				foreach (var file in files)
					AppendFileWithLineNum(sb, file);

				// 写剪贴板
				new Clipboard().SetText(sb.ToString());
				foreach(var file in files){
					System.Console.WriteLine(file);
				}
				return 0;
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine("错误: " + ex.Message);
				return 2;
			}
		}

		private static void CollectFiles(
			string dir,
			List<string> list,
			Regex? includeRx,
			Regex? excludeRx)
		{
			foreach (var f in Directory.GetFiles(dir))
			{
				var abs = Path.GetFullPath(f).Replace('\\', '/');
				if (ShouldProcess(abs, includeRx, excludeRx))
					list.Add(abs);
			}

			foreach (var d in Directory.GetDirectories(dir))
				CollectFiles(d, list, includeRx, excludeRx);
		}

		private static bool ShouldProcess(
			string absolutePath,
			Regex? includeRx,
			Regex? excludeRx)
		{
			var path = absolutePath.Replace('\\', '/');
			if (excludeRx != null && excludeRx.IsMatch(path))
				return false;
			if (includeRx != null && !includeRx.IsMatch(path))
				return false;
			return true;
		}

		private static void AppendFileWithLineNum(StringBuilder sb, string filePath)
		{
			var lines = File.ReadAllLines(filePath, Encoding.UTF8);
			int maxLine = lines.Length;
			int digits = maxLine.ToString().Length;

			sb.AppendLine($"File: {filePath.Replace('\\', '/')}");
			for (int i = 0; i < maxLine; i++)
			{
				sb.Append((i + 1).ToString().PadLeft(digits, '0'));
				sb.Append(": ");
				sb.AppendLine(lines[i]);
			}
			// 文件之间空一行，方便阅读
			sb.AppendLine();
		}
	}
}