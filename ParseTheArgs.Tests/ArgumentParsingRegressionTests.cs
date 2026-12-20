using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using ParseTheArgs.Errors;

namespace ParseTheArgs.Tests
{
    [TestFixture]
    public class ArgumentParsingRegressionTests
    {
        [TestCase("-force")]
        [TestCase("--force")]
        public void Parse_NegativeIntegerFollowedByOption_ParsesBoth(String forceOption)
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Count);
            command.Option(a => a.Force);

            var result = parser.Parse(new[] {"--count", "-5", forceOption});

            result.Errors.Should().BeEmpty();
            var options = (SampleOptions) result.CommandOptions!;
            options.Count.Should().Be(-5);
            options.Force.Should().BeTrue();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Parse_NegativeIntegerInList_PreservesAllValues(Boolean ignoreUnknownOptions)
        {
            var parser = new Parser {IgnoreUnknownOptions = ignoreUnknownOptions};
            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Values);

            var result = parser.Parse(new[] {"--values", "1", "-2", "3"});

            result.Errors.Should().BeEmpty();
            ((SampleOptions) result.CommandOptions!).Values.Should().Equal(1L, -2L, 3L);
        }

        [Test]
        public void Parse_NegativeDecimals_UsesConfiguredNumberFormat()
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            var culture = new CultureInfo("de-DE");
            command.Option(a => a.Amount).FormatProvider(culture);
            command.Option(a => a.Amounts).FormatProvider(culture);

            var result = parser.Parse(new[] {"-amount", "-,5", "--amounts", "1,25", "-2,5", "3,75"});

            result.Errors.Should().BeEmpty();
            var options = (SampleOptions) result.CommandOptions!;
            options.Amount.Should().Be(-0.5M);
            options.Amounts.Should().Equal(1.25M, -2.5M, 3.75M);
        }

        [Test]
        public void Parse_NegativeIntegerWhenSignIsDisallowed_ReportsInvalidFormat()
        {
            var parser = new Parser();
            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Count).Styles(NumberStyles.None);

            var result = parser.Parse(new[] {"--count", "-5"});

            AssertInvalidValue(result, "count", "-5");
        }

        [TestCase("-unknown", "unknown")]
        [TestCase("--unknown", "unknown")]
        [TestCase("-2unknown", "2unknown")]
        public void Parse_UnknownOptionAfterNegativeValue_ReportsUnknownOption(String unknownOption, String optionName)
        {
            var parser = new Parser();
            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Count);

            var result = parser.Parse(new[] {"--count", "-5", unknownOption});

            result.Errors.Should().ContainSingle().Which.Should().BeOfType<UnknownOptionError>()
                .Which.OptionName.Should().Be(optionName);
            ((SampleOptions) result.CommandOptions!).Count.Should().Be(-5);
        }

        [TestCase("op", "999")]
        [TestCase("op", "Subtract,Multiply")]
        [TestCase("ops", "999")]
        [TestCase("ops", "Subtract,Multiply")]
        [TestCase("access", "5")]
        [TestCase("accessList", "5")]
        [TestCase("wideAccess", "9223372036854775809")]
        public void Parse_InvalidEnumValue_ReportsInvalidFormat(String optionName, String value)
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Op);
            command.Option(a => a.Ops);
            command.Option(a => a.Access);
            command.Option(a => a.AccessList);
            command.Option(a => a.WideAccess);

            AssertInvalidValue(parser.Parse(new[] {"--" + optionName, value}), optionName, value);
        }

        [Test]
        public void Parse_ValidEnumValues_AcceptsCaseInsensitiveNamesAndFlags()
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Op);
            command.Option(a => a.Ops);
            command.Option(a => a.Access);
            command.Option(a => a.AccessList);
            command.Option(a => a.WideAccess);

            var result = parser.Parse(new[]
            {
                "--op", "sUbtract", "--ops", "mUltiply", "3", "--access", "rEad,wRite",
                "--accessList", "3", "rEad", "high,write", "--wideAccess", "9223372036854775810"
            });

            result.Errors.Should().BeEmpty();
            var options = (SampleOptions) result.CommandOptions!;
            options.Op.Should().Be(Operation.Subtract);
            options.Ops.Should().Equal(Operation.Multiply, Operation.Divide);
            options.Access.Should().Be(Access.Read | Access.Write);
            options.AccessList.Should().Equal(Access.Read | Access.Write, Access.Read, Access.High | Access.Write);
            options.WideAccess.Should().Be(WideAccess.High | WideAccess.Write);
        }

        [TestCase("date")]
        [TestCase("dates")]
        [TestCase("amount")]
        [TestCase("amounts")]
        [TestCase("op")]
        [TestCase("ops")]
        [TestCase("id")]
        [TestCase("ids")]
        [TestCase("count")]
        [TestCase("values")]
        [TestCase("duration")]
        [TestCase("durations")]
        public void Parse_EmptyOrBlankTypedValue_ReportsInvalidFormat(String optionName)
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Date);
            command.Option(a => a.Dates);
            command.Option(a => a.Amount);
            command.Option(a => a.Amounts);
            command.Option(a => a.Op);
            command.Option(a => a.Ops);
            command.Option(a => a.Id);
            command.Option(a => a.Ids);
            command.Option(a => a.Count);
            command.Option(a => a.Values);
            command.Option(a => a.Duration);
            command.Option(a => a.Durations);

            foreach (var value in new[] {"", " "})
            {
                AssertInvalidValue(parser.Parse(new[] {"--" + optionName, value}), optionName, value);
            }
        }

        [Test]
        public void Parse_OmittedIntegerValue_ReportsMissingValue()
        {
            var parser = new Parser();
            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Count);

            var result = parser.Parse(new[] {"--count"});

            result.Errors.Should().ContainSingle().Which.Should().BeOfType<OptionValueMissingError>()
                .Which.OptionName.Should().Be("count");
        }

        [TestCase("")]
        [TestCase(" ")]
        public void Parse_EmptyOrBlankString_PreservesTheValue(String value)
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Text);
            command.Option(a => a.Texts);

            var result = parser.Parse(new[] {"--text", value, "--texts", "first", value});

            result.Errors.Should().BeEmpty();
            var options = (SampleOptions) result.CommandOptions!;
            options.Text.Should().Be(value);
            options.Texts.Should().Equal("first", value);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Setup_DuplicateOptionName_KeepsTheFirstMapping(Boolean useExplicitNameFirst)
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            if (useExplicitNameFirst)
            {
                command.Option(a => a.Force).Name("delete");
                Assert.Throws<ArgumentException>(() => command.Option(a => a.Delete));
            }
            else
            {
                command.Option(a => a.Delete);
                Assert.Throws<ArgumentException>(() => command.Option(a => a.Force).Name("delete"));
            }

            var result = parser.Parse(new[] {"--delete"});

            result.Errors.Should().BeEmpty();
            var options = (SampleOptions) result.CommandOptions!;
            options.Force.Should().Be(useExplicitNameFirst);
            options.Delete.Should().Be(!useExplicitNameFirst);
        }

        [Test]
        public void Setup_SamePropertyAndSeparateCommands_CanReuseOptionName()
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Delete);
            command.Option(a => a.Delete).Name("delete");
            parser.Setup.Command<OtherOptions>().Name("other").Option(a => a.Verbose).Name("delete");

            var defaultResult = parser.Parse(new[] {"--delete"});
            var namedResult = parser.Parse(new[] {"other", "--delete"});

            defaultResult.Errors.Should().BeEmpty();
            namedResult.Errors.Should().BeEmpty();
            ((SampleOptions) defaultResult.CommandOptions!).Delete.Should().BeTrue();
            ((OtherOptions) namedResult.CommandOptions!).Verbose.Should().BeTrue();
        }

        [Test]
        public void Setup_SecondDefaultCommand_RejectsItAndKeepsTheFirstCommand()
        {
            var parser = new Parser();
            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Count);
            var error = Assert.Throws<InvalidOperationException>(() => parser.Setup.DefaultCommand<OtherOptions>());
            error!.Message.Should().Contain("default command");

            parser.Setup.DefaultCommand<SampleOptions>().Option(a => a.Force);
            parser.Setup.Command<OtherOptions>().Name("other").Option(a => a.Verbose);
            var defaultResult = parser.Parse(new[] {"--count", "12", "--force"});
            var namedResult = parser.Parse(new[] {"other", "--verbose"});

            defaultResult.Errors.Should().BeEmpty();
            namedResult.Errors.Should().BeEmpty();
            var options = (SampleOptions) defaultResult.CommandOptions!;
            options.Count.Should().Be(12);
            options.Force.Should().BeTrue();
            ((OtherOptions) namedResult.CommandOptions!).Verbose.Should().BeTrue();
        }

        [Test]
        public void Parse_DefaultList_GivesEachResultItsOwnCopy()
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            var configuredDefault = new List<Int64> {10};
            command.Option(a => a.Count);
            command.Option(a => a.Values).DefaultValue(configuredDefault);

            var first = (SampleOptions) parser.Parse(new[] {"--count", "1"}).CommandOptions!;
            first.Values!.Add(7);
            var second = (SampleOptions) parser.Parse(new[] {"--count", "2"}).CommandOptions!;

            first.Values.Should().Equal(10L, 7L);
            second.Values.Should().Equal(10L);
            configuredDefault.Should().Equal(10L);
            first.Values.Should().NotBeSameAs(configuredDefault).And.NotBeSameAs(second.Values);
            second.Values.Should().NotBeSameAs(configuredDefault);
        }

        [Test]
        public void Parse_NullDefaultList_AssignsNull()
        {
            var parser = new Parser();
            var command = parser.Setup.DefaultCommand<SampleOptions>();
            command.Option(a => a.Count);
            command.Option(a => a.Values).DefaultValue(null!);

            var result = parser.Parse(new[] {"--count", "1"});

            result.Errors.Should().BeEmpty();
            ((SampleOptions) result.CommandOptions!).Values.Should().BeNull();
        }

        private static void AssertInvalidValue(ParseResult result, String optionName, String value)
        {
            var error = result.Errors.Single().Should().BeOfType<OptionValueInvalidFormatError>().Which;
            error.OptionName.Should().Be(optionName);
            error.InvalidOptionValue.Should().Be(value);
        }

        public class SampleOptions
        {
            public Int64 Count { get; set; }
            public List<Int64>? Values { get; set; } = new List<Int64>();
            public Decimal Amount { get; set; }
            public List<Decimal>? Amounts { get; set; }
            public Operation Op { get; set; }
            public List<Operation>? Ops { get; set; }
            public Access Access { get; set; }
            public List<Access>? AccessList { get; set; }
            public WideAccess WideAccess { get; set; }
            public DateTime Date { get; set; }
            public List<DateTime>? Dates { get; set; }
            public Guid Id { get; set; }
            public List<Guid>? Ids { get; set; }
            public TimeSpan Duration { get; set; }
            public List<TimeSpan>? Durations { get; set; }
            public String? Text { get; set; }
            public List<String>? Texts { get; set; }
            public Boolean Force { get; set; }
            public Boolean Delete { get; set; }
        }

        public class OtherOptions
        {
            public Boolean Verbose { get; set; }
        }

        public enum Operation { Add, Subtract, Multiply, Divide }

        [Flags]
        public enum Access : SByte { Read = 1, Write = 2, High = SByte.MinValue }

        [Flags]
        public enum WideAccess : UInt64 { Write = 2, High = 1UL << 63 }
    }
}
