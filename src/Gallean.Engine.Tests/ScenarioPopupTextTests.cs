namespace Gallean.Engine.Tests;

public sealed class ScenarioPopupTextTests
{
    [Test]
    public void SpeakerAndSpeechTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Spearman\n\"None can pass here.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Spearman", Direction: null, "None can pass here.")));
    }

    [Test]
    public void PunctuationAfterClosingQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Копейщик\n\"Здесь никто не пройдет\".");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Копейщик", Direction: null, "Здесь никто не пройдет.")));
    }

    [Test]
    public void QuoteInsideSpeechTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Elder\n\"We were not allowed to speak on its \"peace council\" at all.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Elder", Direction: null, "We were not allowed to speak on its \"peace council\" at all.")));
    }

    [Test]
    public void NoClosingQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Elder\n\"You will pay for this betrayal.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Elder", Direction: null, "You will pay for this betrayal.")));
    }

    [Test]
    public void SpeechOnlyTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("\"The gates are sealed.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "The gates are sealed.")));
    }

    [Test]
    public void SpeakerOnSpeechLineWithSeveralLinesTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Elder: \"The gates are sealed.\nNone shall enter.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Elder", Direction: null, "The gates are sealed.\nNone shall enter.")));
    }

    [Test]
    public void PlainTextTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("The Emperor was found in the rubble.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "The Emperor was found in the rubble.")));
    }

    [Test]
    public void QuotedSpeakerNameTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Разбойник из \"Призрачных волков\" \n\"Нежить! Каким бы оно ни было...\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Разбойник из \"Призрачных волков\"", Direction: null, "Нежить! Каким бы оно ни было...")));
    }

    [Test]
    public void SpeakerOnSpeechLineTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Ratgeber    \"Schenkt den Drohungen der Elfen keine Beachtung.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Ratgeber", Direction: null, "Schenkt den Drohungen der Elfen keine Beachtung.")));
    }

    [Test]
    public void SpeakerWithColonTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Nain : \"Enfin !\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Nain", Direction: null, "Enfin !")));
    }

    [Test]
    public void SpeakerLabelTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Игнатий:\nСерое Нагорье перед нами, Луксия.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Игнатий", Direction: null, "Серое Нагорье перед нами, Луксия.")));
    }

    [Test]
    public void SpeakerLabelWithQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("King's Guard:\n\"Then you will.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("King's Guard", Direction: null, "Then you will.")));
    }

    [Test]
    public void DialogueDashTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Роланд: \n- Стоило ли меня отрывать от опытов?");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Роланд", Direction: null, "Стоило ли меня отрывать от опытов?")));
    }

    [Test]
    public void DialogueDashWithoutSpaceTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Сквайр:\n—Королева, вы спите?");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Сквайр", Direction: null, "Королева, вы спите?")));
    }

    [Test]
    public void DialogueDashWithSeveralLinesTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Хаархус:\n- Это еще не конец!\nБратья, отступаем!");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Хаархус", Direction: null, "Это еще не конец!\nБратья, отступаем!")));
    }

    [Test]
    public void NegativeNumberAfterLabelTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Бонус для гильдмастера:\n-10% сопротивления ворам");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Бонус для гильдмастера", Direction: null, "-10% сопротивления ворам")));
    }

    [Test]
    public void LabelWithoutTextTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Objective:");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "Objective:")));
    }

    [Test]
    public void SpaceAfterClosingQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Dalcusar: \"Tortio Mento\" !");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Dalcusar", Direction: null, "Tortio Mento !")));
    }

    [Test]
    public void HyphenatedSpeakerTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Finno-Ugr von den Eis-Mar    \"Wir haben schon zu lange unter Euch gelitten!\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Finno-Ugr von den Eis-Mar", Direction: null, "Wir haben schon zu lange unter Euch gelitten!")));
    }

    [Test]
    public void SentenceBeforeQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Sir! We found a letter: \"Bury it by the statue.\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "Sir! We found a letter: \"Bury it by the statue.\"")));
    }

    [Test]
    public void LongPhraseBeforeQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("In the ruins you find a book called \"The Lore of Baba Yaga\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "In the ruins you find a book called \"The Lore of Baba Yaga\"")));
    }

    [Test]
    public void NarrationWithQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("As Erhog vanished, she shouted: \"We will meet again!\" The Emperor was found in the rubble.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "As Erhog vanished, she shouted: \"We will meet again!\" The Emperor was found in the rubble.")));
    }

    [Test]
    public void SpeakerNameTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Arkanis \nNie ma już granicy między snem a rozkładem.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Arkanis", Direction: null, "Nie ma już granicy między snem a rozkładem.")));
    }

    [Test]
    public void SpeakerNameWithDashTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Elficki Wysłannik - list \nTo ostatnie ostrzeżenie.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Elficki Wysłannik - list", Direction: null, "To ostatnie ostrzeżenie.")));
    }

    [Test]
    public void StageDirectionTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Velisytha \n*przymykając oczy*\nMortisss szepcze… Czas powstał z grobu.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Velisytha", "przymykając oczy", "Mortisss szepcze… Czas powstał z grobu.")));
    }

    [Test]
    public void SentenceLineTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("The city has fallen.\nIts walls lie in ruins.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "The city has fallen.\nIts walls lie in ruins.")));
    }

    [Test]
    public void LongLineTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("The next move will generate passages\nto the northern lands.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, Direction: null, "The next move will generate passages\nto the northern lands.")));
    }

    [Test]
    public void StageDirectionOnSpeechLineTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Krwawa Pani \n * wzrok pełen niepokoju* Słyszę pieśń, która nie powinna istnieć.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Krwawa Pani", "wzrok pełen niepokoju", "Słyszę pieśń, która nie powinna istnieć.")));
    }

    [Test]
    public void StageDirectionWithQuoteTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Krwawa Pani - Wizja \n*ostatni szept*\n\"Znajdziecie mnie, tak…\"");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Krwawa Pani - Wizja", "ostatni szept", "Znajdziecie mnie, tak…")));
    }

    [Test]
    public void StageDirectionWithoutSpeakerTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("*Sigh*\nIf you are here to seek audience with our lord, turn back.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText(Speaker: null, "Sigh", "If you are here to seek audience with our lord, turn back.")));
    }

    [Test]
    public void StageDirectionWithoutSpeechTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Patriarcha Bonawentura \n*ostatkami sił zmawia modlitwę i umiera*");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Patriarcha Bonawentura", Direction: null, "*ostatkami sił zmawia modlitwę i umiera*")));
    }

    [Test]
    public void StageDirectionInsideSpeechTest()
    {
        ScenarioPopupText actual = ScenarioPopupText.Parse("Arkanis \nZnaleźliśmy modlitwy.\n*krótka pauza*\nBłagali o pomoc.");

        Assert.That(actual, Is.EqualTo(new ScenarioPopupText("Arkanis", Direction: null, "Znaleźliśmy modlitwy.\n*krótka pauza*\nBłagali o pomoc.")));
    }
}
