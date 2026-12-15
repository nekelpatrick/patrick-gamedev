using System.Text;
using NUnit.Framework;
using TechDemo.Editor;

namespace TechDemo.Tests
{
    public sealed class ModelImportTests
    {
        private static byte[] Fbx(params string[] names)
        {
            var text = new StringBuilder("Kaydara FBX Binary  ");
            for (var i = 0; i < names.Length; i++)
            {
                text.Append('\u000e').Append(names[i]).Append('\u0000').Append('\u0001').Append("Model");
            }
            return Encoding.ASCII.GetBytes(text.ToString());
        }

        [Test]
        public void NamesBone_RigKeepsTheBone_FindsIt()
        {
            Assert.IsTrue(ModelImport.NamesBone(Fbx("mixamorig:Hips", "mixamorig:Spine"), "mixamorig:Hips"));
        }

        [Test]
        public void NamesBone_NewRigWithoutThePrefix_MissesTheOldName()
        {
            Assert.IsFalse(ModelImport.NamesBone(Fbx("Hips", "Spine02"), "mixamorig:Hips"));
        }

        [Test]
        public void NamesBone_ShortNameInsideAPrefixedOne_DoesNotCount()
        {
            Assert.IsFalse(ModelImport.NamesBone(Fbx("mixamorig:Hips"), "Hips"));
            Assert.IsTrue(ModelImport.NamesBone(Fbx("Hips"), "Hips"));
        }
    }
}
