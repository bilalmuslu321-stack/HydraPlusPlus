using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HydraMenu.scripting
{
	internal enum ScriptTokenKind
	{
		Ident,
		Number,
		Text,
		Symbol,
		Newline,
		End
	}

	internal struct ScriptToken
	{
		public ScriptTokenKind Kind;
		public string Text;
		public double Number;
	}

	// One line of the language is one statement; blocks use { } and newlines separate statements.
	internal static class ScriptLexer
	{
		public static List<ScriptToken> Tokenize(string source)
		{
			List<ScriptToken> tokens = new List<ScriptToken>();

			if(source == null) source = "";

			int index = 0;

			while(index < source.Length)
			{
				char character = source[index];

				if(character == '\r')
				{
					index++;
					continue;
				}

				if(character == '\n')
				{
					tokens.Add(Make(ScriptTokenKind.Newline, "\n", 0));
					index++;
					continue;
				}

				if(character == ' ' || character == '\t')
				{
					index++;
					continue;
				}

				// Comments run to the end of the line
				if(character == '#')
				{
					while(index < source.Length && source[index] != '\n') index++;

					continue;
				}

				if(character == '"')
				{
					index++;

					StringBuilder text = new StringBuilder();

					while(index < source.Length && source[index] != '"')
					{
						text.Append(source[index]);
						index++;
					}

					if(index < source.Length) index++;

					tokens.Add(Make(ScriptTokenKind.Text, text.ToString(), 0));

					continue;
				}

				if(char.IsDigit(character) || (character == '.' && index + 1 < source.Length && char.IsDigit(source[index + 1])))
				{
					int start = index;

					while(index < source.Length && (char.IsDigit(source[index]) || source[index] == '.')) index++;

					double number;

					double.TryParse(source.Substring(start, index - start), NumberStyles.Float, CultureInfo.InvariantCulture, out number);

					tokens.Add(Make(ScriptTokenKind.Number, null, number));

					continue;
				}

				if(char.IsLetter(character) || character == '_')
				{
					int start = index;

					while(index < source.Length && (char.IsLetterOrDigit(source[index]) || source[index] == '_')) index++;

					tokens.Add(Make(ScriptTokenKind.Ident, source.Substring(start, index - start).ToLowerInvariant(), 0));

					continue;
				}

				if(index + 1 < source.Length)
				{
					string pair = source.Substring(index, 2);

					if(pair == "==" || pair == "!=" || pair == "<=" || pair == ">=" || pair == "&&" || pair == "||")
					{
						tokens.Add(Make(ScriptTokenKind.Symbol, pair, 0));
						index += 2;

						continue;
					}
				}

				tokens.Add(Make(ScriptTokenKind.Symbol, character.ToString(), 0));
				index++;
			}

			tokens.Add(Make(ScriptTokenKind.End, "", 0));

			return tokens;
		}

		private static ScriptToken Make(ScriptTokenKind kind, string text, double number)
		{
			ScriptToken token = new ScriptToken();

			token.Kind = kind;
			token.Text = text;
			token.Number = number;

			return token;
		}
	}

	internal abstract class ScriptStatement
	{
		public abstract void Run(ScriptRuntime runtime);
	}

	// A normal command: print "text", kill host, wait 1, fix, ...
	internal class CommandStatement : ScriptStatement
	{
		public string Verb;
		public List<ScriptExpr> Arguments = new List<ScriptExpr>();

		public override void Run(ScriptRuntime runtime)
		{
			runtime.Invoke(Verb, Arguments);
		}
	}

	internal class LetStatement : ScriptStatement
	{
		public string Name;
		public ScriptExpr Value;

		public override void Run(ScriptRuntime runtime)
		{
			runtime.SetValue(Name, Value == null ? ScriptValue.Empty() : Value.Eval(runtime));
		}
	}

	internal class IfStatement : ScriptStatement
	{
		public ScriptExpr Condition;
		public List<ScriptStatement> Then = new List<ScriptStatement>();
		public List<ScriptStatement> Else = new List<ScriptStatement>();

		public override void Run(ScriptRuntime runtime)
		{
			bool condition = Condition != null && Condition.Eval(runtime).Truthy;

			if(condition)
			{
				if(Then.Count > 0) runtime.ExecuteBlock(Then);
			}
			else if(Else.Count > 0)
			{
				runtime.ExecuteBlock(Else);
			}
		}
	}

	internal class RepeatStatement : ScriptStatement
	{
		public ScriptExpr Count;
		public List<ScriptStatement> Body = new List<ScriptStatement>();

		public override void Run(ScriptRuntime runtime)
		{
			int count = Count == null ? 0 : (int)Math.Round(Count.Eval(runtime).AsNumber());

			if(count > 0 && Body.Count > 0) runtime.ExecuteRepeat(count, Body);
		}
	}

	internal class ForStatement : ScriptStatement
	{
		public string Name;
		public ScriptExpr Source;
		public List<ScriptStatement> Body = new List<ScriptStatement>();

		public override void Run(ScriptRuntime runtime)
		{
			ScriptValue source = Source == null ? ScriptValue.Empty() : Source.Eval(runtime);

			List<PlayerControl> players = source.Kind == ScriptKind.Players ? source.Players : null;

			if(players == null && source.Kind == ScriptKind.Player && source.Player != null)
			{
				players = new List<PlayerControl>();
				players.Add(source.Player);
			}

			if(players == null || players.Count == 0 || Body.Count == 0) return;

			runtime.ExecuteEach(Name, players, Body);
		}
	}

	internal abstract class ScriptExpr
	{
		public abstract ScriptValue Eval(ScriptRuntime runtime);
	}

	internal class LiteralExpr : ScriptExpr
	{
		public ScriptValue Value;

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			return Value;
		}
	}

	internal class VariableExpr : ScriptExpr
	{
		public string Name;

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			return runtime.GetValue(Name);
		}
	}

	internal class MemberExpr : ScriptExpr
	{
		public ScriptExpr Target;
		public string Member;

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			return runtime.Member(Target == null ? ScriptValue.Empty() : Target.Eval(runtime), Member);
		}
	}

	internal class UnaryExpr : ScriptExpr
	{
		public string Operator;
		public ScriptExpr Operand;

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			ScriptValue value = Operand == null ? ScriptValue.Empty() : Operand.Eval(runtime);

			if(Operator == "not") return ScriptValue.FromFlag(!value.Truthy);

			return ScriptValue.FromNumber(-value.AsNumber());
		}
	}

	internal class BinaryExpr : ScriptExpr
	{
		public string Operator;
		public ScriptExpr Left;
		public ScriptExpr Right;

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			ScriptValue left = Left == null ? ScriptValue.Empty() : Left.Eval(runtime);

			if(Operator == "and") return ScriptValue.FromFlag(left.Truthy && (Right != null && Right.Eval(runtime).Truthy));
			if(Operator == "or") return ScriptValue.FromFlag(left.Truthy || (Right != null && Right.Eval(runtime).Truthy));

			ScriptValue right = Right == null ? ScriptValue.Empty() : Right.Eval(runtime);

			switch(Operator)
			{
				case "+":
					if(left.Kind == ScriptKind.Text || right.Kind == ScriptKind.Text) return ScriptValue.FromText(left.AsText() + right.AsText());
					return ScriptValue.FromNumber(left.AsNumber() + right.AsNumber());

				case "-": return ScriptValue.FromNumber(left.AsNumber() - right.AsNumber());
				case "*": return ScriptValue.FromNumber(left.AsNumber() * right.AsNumber());
				case "/":
				{
					double divisor = right.AsNumber();

					return ScriptValue.FromNumber(Math.Abs(divisor) < 0.000001 ? 0 : left.AsNumber() / divisor);
				}
				case "%":
				{
					double divisor = right.AsNumber();

					return ScriptValue.FromNumber(Math.Abs(divisor) < 0.000001 ? 0 : left.AsNumber() % divisor);
				}
				case "==": return ScriptValue.FromFlag(ScriptValue.Equal(left, right));
				case "!=": return ScriptValue.FromFlag(!ScriptValue.Equal(left, right));
				case "<": return ScriptValue.FromFlag(left.AsNumber() < right.AsNumber());
				case "<=": return ScriptValue.FromFlag(left.AsNumber() <= right.AsNumber());
				case ">": return ScriptValue.FromFlag(left.AsNumber() > right.AsNumber());
				case ">=": return ScriptValue.FromFlag(left.AsNumber() >= right.AsNumber());
				default: return ScriptValue.Empty();
			}
		}
	}

	internal class CallExpr : ScriptExpr
	{
		public string Name;
		public List<ScriptExpr> Arguments = new List<ScriptExpr>();

		public override ScriptValue Eval(ScriptRuntime runtime)
		{
			return runtime.Call(Name, Arguments);
		}
	}

	internal class ScriptParser
	{
		private readonly List<ScriptToken> tokens;
		private int position;

		private ScriptParser(List<ScriptToken> tokens)
		{
			this.tokens = tokens;
		}

		public static List<ScriptStatement> Parse(string source)
		{
			ScriptParser parser = new ScriptParser(ScriptLexer.Tokenize(source));

			return parser.ParseBlock(false);
		}

		private ScriptToken Peek()
		{
			return tokens[Math.Min(position, tokens.Count - 1)];
		}

		private ScriptToken Next()
		{
			ScriptToken token = Peek();

			if(position < tokens.Count - 1) position++;

			return token;
		}

		private bool PeekSymbol(string symbol)
		{
			ScriptToken token = Peek();

			return token.Kind == ScriptTokenKind.Symbol && token.Text == symbol;
		}

		private bool PeekKeyword(string keyword)
		{
			ScriptToken token = Peek();

			return token.Kind == ScriptTokenKind.Ident && token.Text == keyword;
		}

		private void SkipNewlines()
		{
			while(Peek().Kind == ScriptTokenKind.Newline) Next();
		}

		private List<ScriptStatement> ParseBlock(bool inBraces)
		{
			List<ScriptStatement> body = new List<ScriptStatement>();

			while(true)
			{
				SkipNewlines();

				ScriptToken token = Peek();

				if(token.Kind == ScriptTokenKind.End) break;

				if(inBraces && token.Kind == ScriptTokenKind.Symbol && token.Text == "}")
				{
					Next();
					break;
				}

				ScriptStatement statement = ParseStatement();

				if(statement == null)
				{
					// Never spin on a token that does not start a statement
					if(Peek().Kind != ScriptTokenKind.Newline && Peek().Kind != ScriptTokenKind.End) Next();

					continue;
				}

				body.Add(statement);
			}

			return body;
		}

		private ScriptStatement ParseStatement()
		{
			if(PeekKeyword("if")) return ParseIf();
			if(PeekKeyword("repeat")) return ParseRepeat();
			if(PeekKeyword("for")) return ParseFor();
			if(PeekKeyword("let")) return ParseLet();

			// name = value
			if(Peek().Kind == ScriptTokenKind.Ident && position + 1 < tokens.Count)
			{
				ScriptToken after = tokens[position + 1];

				if(after.Kind == ScriptTokenKind.Symbol && after.Text == "=")
				{
					LetStatement assignment = new LetStatement();

					assignment.Name = Next().Text;
					Next(); // '='
					assignment.Value = ParseExpression();

					return assignment;
				}
			}

			return ParseCommand();
		}

		private ScriptStatement ParseIf()
		{
			Next(); // if

			IfStatement statement = new IfStatement();

			statement.Condition = ParseExpression();
			statement.Then = ParseBlockBody();

			SkipNewlines();

			if(PeekKeyword("else"))
			{
				Next();
				statement.Else = ParseBlockBody();
			}

			return statement;
		}

		private ScriptStatement ParseRepeat()
		{
			Next(); // repeat

			RepeatStatement statement = new RepeatStatement();

			statement.Count = ParseExpression();
			statement.Body = ParseBlockBody();

			return statement;
		}

		private ScriptStatement ParseFor()
		{
			Next(); // for

			ForStatement statement = new ForStatement();

			ScriptToken name = Next();

			if(name.Kind == ScriptTokenKind.Ident) statement.Name = name.Text;

			if(PeekKeyword("in")) Next();

			statement.Source = ParseExpression();
			statement.Body = ParseBlockBody();

			return statement;
		}

		private ScriptStatement ParseLet()
		{
			Next(); // let

			LetStatement statement = new LetStatement();

			ScriptToken name = Next();

			if(name.Kind == ScriptTokenKind.Ident) statement.Name = name.Text;

			if(PeekSymbol("=")) Next();

			statement.Value = ParseExpression();

			return statement;
		}

		// A block is either `{ ... }` or a single rest-of-line statement
		private List<ScriptStatement> ParseBlockBody()
		{
			SkipNewlines();

			if(PeekSymbol("{"))
			{
				Next();

				return ParseBlock(true);
			}

			List<ScriptStatement> single = new List<ScriptStatement>();
			ScriptStatement statement = ParseStatement();

			if(statement != null) single.Add(statement);

			return single;
		}

		private ScriptStatement ParseCommand()
		{
			ScriptToken verb = Peek();

			if(verb.Kind != ScriptTokenKind.Ident) return null;

			Next();

			CommandStatement statement = new CommandStatement();

			statement.Verb = verb.Text;

			if(PeekSymbol("("))
			{
				Next();

				statement.Arguments = ParseArgumentList();

				if(PeekSymbol(")")) Next();
			}
			else
			{
				while(true)
				{
					ScriptToken token = Peek();

					if(token.Kind == ScriptTokenKind.Newline || token.Kind == ScriptTokenKind.End) break;
					if(token.Kind == ScriptTokenKind.Symbol && token.Text == "}") break;

					ScriptExpr argument = ParseSimple();

					if(argument == null)
					{
						Next();
						continue;
					}

					statement.Arguments.Add(argument);
				}
			}

			return statement;
		}

		private List<ScriptExpr> ParseArgumentList()
		{
			List<ScriptExpr> arguments = new List<ScriptExpr>();

			while(true)
			{
				if(PeekSymbol(")") || Peek().Kind == ScriptTokenKind.End || Peek().Kind == ScriptTokenKind.Newline) break;

				arguments.Add(ParseExpression());

				if(PeekSymbol(",")) Next();
			}

			return arguments;
		}

		// A bare value (no operators): used for the whitespace separated command arguments
		private ScriptExpr ParseSimple()
		{
			ScriptToken token = Peek();

			if(token.Kind == ScriptTokenKind.Number)
			{
				Next();

				return new LiteralExpr { Value = ScriptValue.FromNumber(token.Number) };
			}

			if(token.Kind == ScriptTokenKind.Text)
			{
				Next();

				return new LiteralExpr { Value = ScriptValue.FromText(token.Text) };
			}

			if(token.Kind != ScriptTokenKind.Ident) return null;

			Next();

			ScriptExpr expression = new VariableExpr { Name = token.Text };

			while(PeekSymbol("."))
			{
				Next();

				ScriptToken member = Next();

				if(member.Kind != ScriptTokenKind.Ident) break;

				expression = new MemberExpr { Target = expression, Member = member.Text };
			}

			return expression;
		}

		private ScriptExpr ParseExpression()
		{
			return ParseOr();
		}

		private ScriptExpr ParseOr()
		{
			ScriptExpr left = ParseAnd();

			while(PeekKeyword("or") || PeekSymbol("||"))
			{
				Next();
				left = new BinaryExpr { Operator = "or", Left = left, Right = ParseAnd() };
			}

			return left;
		}

		private ScriptExpr ParseAnd()
		{
			ScriptExpr left = ParseEquality();

			while(PeekKeyword("and") || PeekSymbol("&&"))
			{
				Next();
				left = new BinaryExpr { Operator = "and", Left = left, Right = ParseEquality() };
			}

			return left;
		}

		private ScriptExpr ParseEquality()
		{
			ScriptExpr left = ParseComparison();

			while(PeekSymbol("==") || PeekSymbol("!="))
			{
				string op = Next().Text;
				left = new BinaryExpr { Operator = op, Left = left, Right = ParseComparison() };
			}

			return left;
		}

		private ScriptExpr ParseComparison()
		{
			ScriptExpr left = ParseAdditive();

			while(PeekSymbol("<") || PeekSymbol("<=") || PeekSymbol(">") || PeekSymbol(">="))
			{
				string op = Next().Text;
				left = new BinaryExpr { Operator = op, Left = left, Right = ParseAdditive() };
			}

			return left;
		}

		private ScriptExpr ParseAdditive()
		{
			ScriptExpr left = ParseMultiplicative();

			while(PeekSymbol("+") || PeekSymbol("-"))
			{
				string op = Next().Text;
				left = new BinaryExpr { Operator = op, Left = left, Right = ParseMultiplicative() };
			}

			return left;
		}

		private ScriptExpr ParseMultiplicative()
		{
			ScriptExpr left = ParseUnary();

			while(PeekSymbol("*") || PeekSymbol("/") || PeekSymbol("%"))
			{
				string op = Next().Text;
				left = new BinaryExpr { Operator = op, Left = left, Right = ParseUnary() };
			}

			return left;
		}

		private ScriptExpr ParseUnary()
		{
			if(PeekKeyword("not") || PeekSymbol("-"))
			{
				string op = Next().Text;

				return new UnaryExpr { Operator = op == "-" ? "-" : "not", Operand = ParseUnary() };
			}

			return ParsePrimary();
		}

		private ScriptExpr ParsePrimary()
		{
			ScriptToken token = Next();

			if(token.Kind == ScriptTokenKind.Number) return new LiteralExpr { Value = ScriptValue.FromNumber(token.Number) };

			if(token.Kind == ScriptTokenKind.Text) return new LiteralExpr { Value = ScriptValue.FromText(token.Text) };

			if(token.Kind == ScriptTokenKind.Symbol && token.Text == "(")
			{
				ScriptExpr inner = ParseExpression();

				if(PeekSymbol(")")) Next();

				return inner;
			}

			if(token.Kind != ScriptTokenKind.Ident) return new LiteralExpr { Value = ScriptValue.Empty() };

			ScriptExpr expression;

			if(PeekSymbol("("))
			{
				Next();

				CallExpr call = new CallExpr { Name = token.Text };
				call.Arguments = ParseArgumentList();

				if(PeekSymbol(")")) Next();

				expression = call;
			}
			else
			{
				expression = new VariableExpr { Name = token.Text };
			}

			while(PeekSymbol("."))
			{
				Next();

				ScriptToken member = Next();

				if(member.Kind != ScriptTokenKind.Ident) break;

				expression = new MemberExpr { Target = expression, Member = member.Text };
			}

			return expression;
		}
	}
}
