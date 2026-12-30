using System;
using RackCad.Application.Persistence;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-95: one text of a design changed alone. The name (I-81) and the identity (I-95) share only this; each keeps its rules in its own tests.</summary>
    public class RackDesignTextTests
    {
        private static readonly string[] Inner = { "Parte", "Id" };

        private static string Replace(string json, params string[][] paths) => RackDesignText.Replace(json, paths, "n\"1");

        [Fact]
        public void OnlyThatTextChangesAndTheRestStaysCharacterByCharacter()
        {
            const string design = "{ /* nota */ \"id\" : \"raiz\",\n  \"Nuevo\": { \"Id\": [1.0, 2e3] },\r\n  \"parte\": {\"Otro\":\"\\u00e1\", \"ID\" : \"viejo\", },\n}";
            Assert.Equal(design.Replace("\"viejo\"", "\"n\\u00221\""), Replace(design, Inner));
            Assert.Equal(design.Replace("\"raiz\"", "\"n\\u00221\""), Replace(design, new[] { "Id" }));
        }

        [Fact]
        public void AMissingMemberIsAddedAndAMissingParentIsNot()
        {
            Assert.Equal("{\"Parte\":{\"Id\":\"n\\u00221\",\"A\":1}}", Replace("{\"Parte\":{\"A\":1}}", Inner));
            Assert.Equal("{\"Parte\":{\"Id\":\"n\\u00221\"}}", Replace("{\"Parte\":{}}", Inner));
            Assert.Equal("{\"Parte\":{\"Id\":\"n\\u00221\"}}", Replace("{\"Parte\":{\"Id\":null}}", Inner));
            Assert.Null(Replace("{\"A\":1}", Inner));
            Assert.Null(Replace("{\"Parte\":null}", Inner));
            Assert.Null(Replace("[]", Inner));
        }

        [Fact]
        public void EveryPathThatHasWhereToBeIsWritten()
            => Assert.Equal("{\"B\":{\"Id\":\"n\\u00221\"},\"A\":{\"Id\":\"n\\u00221\"}}",
                Replace("{\"B\":{\"Id\":\"1\"},\"A\":{\"Id\":\"2\"}}", new[] { "A", "Id" }, new[] { "B", "Id" }, new[] { "C", "Id" }));

        [Fact]
        public void WhatCannotBeToldIsNotWritten()
        {
            Assert.Contains("más de una vez", Assert.Throws<InvalidOperationException>(() => Replace("{\"Parte\":{\"Id\":\"1\",\"id\":\"2\"}}", Inner)).Message);
            Assert.Contains("no es un texto", Assert.Throws<InvalidOperationException>(() => Replace("{\"Parte\":{\"Id\":7}}", Inner)).Message);
            Assert.ThrowsAny<Exception>(() => Replace("no es un diseño", Inner));
        }

        [Fact]
        public void AMemberOfTheRootIsFoundWithoutLookingAtTheCase()
        {
            Assert.True(RackDesignText.HasMember("{\"A\":{\"x\":1},\"KIND\":0}", "kind"));
            Assert.False(RackDesignText.HasMember("{\"A\":{\"kind\":1}}", "kind"));
            Assert.False(RackDesignText.HasMember("[\"kind\"]", "kind"));
        }
    }
}
