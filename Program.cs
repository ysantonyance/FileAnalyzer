using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace FileAnalyzer
{
    class Program
    {
        static bool isRunning = true;
        static bool isPaused = false;
        static object locker = new object();

        static int filesProcessed = 0;
        static int matchesFound = 0;
        static int activeThreads = 0;

        static List<string> results = new List<string>();

        static void Main()
        {
            Console.WriteLine("Search for a word in files");

            Console.Write("Enter directory: ");
            string dir = Console.ReadLine();

            Console.Write("Enter keyword: ");
            string keyword = Console.ReadLine();

            if (!Directory.Exists(dir))
            {
                Console.WriteLine("Directory not found!");
                Console.ReadKey();
                return;
            }

            string[] files = GetAllTextFiles(dir).ToArray();

            if (files.Length == 0)
            {
                Console.WriteLine("No text files found.");
                Console.ReadKey();
                return;
            }

            Console.WriteLine("\n[Search started]\n");

            int threadCount = 3;
            int partSize = (int)Math.Ceiling(files.Length / (double)threadCount);
            Thread[] threads = new Thread[threadCount];

            for (int i = 0; i < threadCount; i++)
            {
                int start = i * partSize;
                int end = Math.Min(start + partSize, files.Length);
                threads[i] = new Thread(() => Search(files, start, end, keyword));
                threads[i].IsBackground = true;
                threads[i].Start();
            }

            while (isRunning)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;

                    switch (key)
                    {
                        case ConsoleKey.P: isPaused = true; break;
                        case ConsoleKey.R: isPaused = false; break;
                        case ConsoleKey.S: isRunning = false; isPaused = false; break;
                        case ConsoleKey.Escape: Environment.Exit(0); break;
                    }
                }

                lock (locker)
                {
                    Console.Clear();
                    Console.WriteLine("Search running...\n");
                    Console.WriteLine($"Files processed: {filesProcessed}/{files.Length}");
                    Console.WriteLine($"Matches found: {matchesFound}");
                    Console.WriteLine($"Active threads: {activeThreads}");
                }

                Console.WriteLine("\nCommands: P - pause, R - resume, S - stop, Esc - exit");
                Thread.Sleep(200);
            }

            foreach (var t in threads) t.Join();

            Console.WriteLine("\nRESULTS:\n");
            foreach (var r in results) Console.WriteLine(r);

            Console.WriteLine("\nFinished.");
        }

        static List<string> GetAllTextFiles(string root)
        {
            var files = new List<string>();

            try { files.AddRange(Directory.GetFiles(root, "*.txt")); }
            catch 
            { 
            }

            try
            {
                foreach (var dir in Directory.GetDirectories(root))
                {
                    files.AddRange(GetAllTextFiles(dir));
                }
            }
            catch 
            { 
            }

            return files;
        }

        static void Search(string[] files, int start, int end, string keyword)
        {
            lock (locker) activeThreads++;

            for (int i = start; i < end && isRunning; i++)
            {
                while (isPaused && isRunning)
                    Thread.Sleep(100);

                try
                {
                    int lineNum = 0;
                    foreach (var line in File.ReadLines(files[i]))
                    {
                        lineNum++;
                        if (line.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            lock (locker)
                            {
                                matchesFound++;
                                results.Add($"{files[i]} (line {lineNum}): {line.Trim()}");
                            }
                        }
                    }
                }
                catch 
                { 
                }

                lock (locker) filesProcessed++;
            }

            lock (locker) activeThreads--;
        }
    }
}