using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanPluralRuleTests
    {
        private static readonly double[] Numbers =
        {
            0, 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 12, 14, 19, 20, 21, 22, 24, 100, 101, 102, 103, 111, 112, 1000000, 0.5, 1.5
        };

        [TestCase("bo dz id ig ja jv km ko lo ms my sah su th to vi wo yo yue zh", "other other other other other other other other other other other other other other other other other other other other other other other other other other other")]
        [TestCase("am as bn fa gu hi kn zu", "one one other other other other other other other other other other other other other other other other other other other other other other other one other")]
        [TestCase("ak ln mg pa si ti wa", "one one other other other other other other other other other other other other other other other other other other other other other other other other other")]
        [TestCase("ff hy kab", "one one other other other other other other other other other other other other other other other other other other other other other other other one one")]
        [TestCase("da", "other one other other other other other other other other other other other other other other other other other other other other other other other one one")]
        [TestCase("fr pt", "one one other other other other other other other other other other other other other other other other other other other other other other many one one")]
        [TestCase("ca es it pt-pt", "other one other other other other other other other other other other other other other other other other other other other other other other many other other")]
        [TestCase("is mk", "other one other other other other other other other other other other other other other one other other other one other other other other other other other")]
        [TestCase("bs hr sr", "other one few few few other other other other other other other other other other one few few other one few few other other other other other")]
        [TestCase("be ru uk", "many one few few few many many many many many many many many many many one few few many one few few many many many other other")]
        [TestCase("pl", "many one few few few many many many many many many many many many many many few few many many few few many many many other other")]
        [TestCase("cs sk", "other one few few few other other other other other other other other other other other other other other other other other other other other many many")]
        [TestCase("sl", "other one two few few other other other other other other other other other other other other other other one two few other other other few few")]
        [TestCase("lt", "other one few few few few few few few other other other other other other one few few other one few few other other other many many")]
        [TestCase("lv", "zero one other other other other other other other zero zero zero zero zero zero one other other zero one other other zero zero zero other other")]
        [TestCase("ro", "few one few few few few few few few few few few few few other other other other other few few few few few other few few")]
        [TestCase("ceb fil tl", "one one one one other one other one other one one one other other one one one other one one one one one one one one one")]
        [TestCase("he", "other one two other other other other other other other other other other other other other other other other other other other other other other one other")]
        [TestCase("ar", "zero one two few few few few few few few many many many many many many many many other other other few many many other other other")]
        [TestCase("mt", "few one two few few few few few few few many many many many other other other other other other other few many many other other other")]
        [TestCase("ga", "other one two few few few few many many many other other other other other other other other other other other other other other other other other")]
        [TestCase("cy", "zero one two few other other many other other other other other other other other other other other other other other other other other other other other")]
        [TestCase("en de sv tr", "other one other other other other other other other other other other other other other other other other other other other other other other other other other")]
        public void GetForm_Languages_MatchOfficialPluralData(string languages, string forms)
        {
            string[] form_array = forms.Split(' ');

            Assert.That(form_array, Has.Length.EqualTo(Numbers.Length));

            foreach (string language in languages.Split(' '))
            {
                for (int i = 0; i < Numbers.Length; i++) Assert.That(PhanPluralRule.GetForm(language, Numbers[i]), Is.EqualTo(form_array[i]), $"{language}: {Numbers[i]}");
            }
        }

        [Test]
        public void GetForm_UnknownLanguage_UsesOneAndOther()
        {
            Assert.That(PhanPluralRule.GetForm("klingon", 1), Is.EqualTo(PhanPluralRule.ONE));
            Assert.That(PhanPluralRule.GetForm("klingon", 0), Is.EqualTo(PhanPluralRule.OTHER));
            Assert.That(PhanPluralRule.GetForm("", 2), Is.EqualTo(PhanPluralRule.OTHER));
        }

        [TestCase("ru-RU", 2, PhanPluralRule.FEW)]
        [TestCase("RU", 2, PhanPluralRule.FEW)]
        [TestCase("de-AT", 1, PhanPluralRule.ONE)]
        [TestCase("zh-Hant-TW", 1, PhanPluralRule.OTHER)]
        [TestCase("pt-BR", 0, PhanPluralRule.ONE)]
        [TestCase("pt-PT", 0, PhanPluralRule.OTHER)]
        public void GetForm_Region_UsesBaseLanguageExceptPortugal(string language, int number, string form)
        {
            Assert.That(PhanPluralRule.GetForm(language, number), Is.EqualTo(form));
        }

        [Test]
        public void GetForm_EveryNumberType_IsRead()
        {
            foreach (object value in new object[] { (byte)1, (short)1, 1, 1u, 1L, 1UL, 1f, 1d, 1m, "1", -1 })
            {
                Assert.That(PhanPluralRule.GetForm("en", value), Is.EqualTo(PhanPluralRule.ONE), value.GetType().Name);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("one")]
        [TestCase(true)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void GetForm_NoNumber_ReturnsOther(object value)
        {
            Assert.That(PhanPluralRule.GetForm("en", value), Is.EqualTo(PhanPluralRule.OTHER));
        }

        [Test]
        public void GetForm_OtherCulture_ReadsFractionsTheSame()
        {
            CultureInfo culture = Thread.CurrentThread.CurrentCulture;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.That(PhanPluralRule.GetForm("cs", 1.5f), Is.EqualTo(PhanPluralRule.MANY));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = culture;
            }
        }
    }
}
