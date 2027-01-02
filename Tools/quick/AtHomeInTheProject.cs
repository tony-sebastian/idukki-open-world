using System;
using System.IO;
using NUnit.Framework;

/// <summary>Some of these tests read files of the project by the way they have from the folder Game, as Unity starts them there. So are they here.</summary>
[SetUpFixture]
public sealed class AtHomeInTheProject
{
    [OneTimeSetUp]
    public void GoHome()
    {
        string folder = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(folder, "Game", "Assets")))
        {
            folder = Path.GetDirectoryName(folder) ?? throw new DirectoryNotFoundException("Game/Assets above " + AppContext.BaseDirectory);
        }

        Environment.CurrentDirectory = Path.Combine(folder, "Game");
    }
}
