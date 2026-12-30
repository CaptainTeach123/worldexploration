using System.IO;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class SaveTests
    {
        private const string Token = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

        [Test]
        public void ACharacterComesBack()
        {
            string folder = Worlds.Folder();
            var saves = new FileSaves(folder);
            for (int i = 0; i < 200; i++) saves.SaveCharacter(Token, new CharacterSave { Name = "Mara", X = i, Calling = CallingId.Farmer });
            CharacterSave? back = new FileSaves(folder) is var _ ? saves.LoadCharacterAsync(Token).Result : null;
            Assert.That(back!.X, Is.EqualTo(199));
            Assert.That(back.Calling, Is.EqualTo(CallingId.Farmer));
            Assert.That(saves.LoadCharacterAsync(Token.Replace('a', 'f')).Result, Is.Null);
        }

        [Test]
        public void ADamagedSaveFallsBackToTheOneBefore()
        {
            string folder = Worlds.Folder();
            var saves = new FileSaves(folder);
            saves.SaveCharacter(Token, new CharacterSave { Name = "Mara", X = 1 }); saves.Flush();
            saves.SaveCharacter(Token, new CharacterSave { Name = "Mara", X = 2 }); saves.Flush();
            string file = Directory.GetFiles(folder, "character-*.json").Single();
            File.WriteAllText(file, "{\"name\":\"Ma");
            Assert.That(saves.LoadCharacterAsync(Token).Result!.X, Is.EqualTo(1));
            File.WriteAllText(file + ".old", "");
            Assert.That(async () => await saves.LoadCharacterAsync(Token), Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void TheWorldComesBack()
        {
            string folder = Worlds.Folder();
            var saves = new FileSaves(folder);
            Assert.That(saves.LoadWorld(), Is.Null);
            GameServer server = Worlds.Server(saves);
            for (int i = 0; i < 300; i++) server.Tick();
            server.SaveAll(); saves.Flush();
            WorldSave back = saves.LoadWorld()!;
            Assert.That(back.Time, Is.EqualTo(server.Clock.Time));
            Worlds.Server(saves).Restore(back);
        }

        [Test]
        public void TheProfileRemembers()
        {
            string file = Path.Combine(Worlds.Folder(), "deeper", "profile.json");
            var p = new Profile(file) { Calling = CallingId.Cook };
            p["name"] = "Mära \"the\" Quiet"; p.SetNumber("volume", 0.35); p.Remember(Profile.Solo, CallingId.Cook, Token);
            p.Save(); p.Save();
            var q = new Profile(file);
            Assert.That((q.Calling, q["name"], q.Number("volume", 1), q.Token(Profile.Solo, CallingId.Cook)), Is.EqualTo((CallingId.Cook, "Mära \"the\" Quiet", 0.35, Token)));
            q.Forget(Profile.Solo, CallingId.Cook);
            Assert.That(q.Token(Profile.Solo, CallingId.Cook), Is.Null);
            File.WriteAllText(file, "nonsense");
            Assert.That(new Profile(file)["name"], Is.Null);
        }
    }
}
