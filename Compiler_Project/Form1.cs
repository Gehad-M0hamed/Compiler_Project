using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace Compiler_Project
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string inputString = textBox1.Text;

            string keywords = @"\b(int|float|string|read|write|repeat|until|if|elseif|else|then|return|endl|main|end)\b";
            string numbers = @"\b[0-9]+(\.[0-9]+)?\b";
            string strings = "\"[^\"]*\"";
            string comments = @"/\.?\*/";
            string functionCall = @"\b[a-zA-Z][a-zA-Z0-9]\s\(([^)]*)\)";
            string identifiers = @"\b[a-zA-Z][a-zA-Z0-9]*\b";
            string operators = @":=|[+\-*/<>=]|<>|&&|\|\|";
            string symbols = @"[(),;{}]";

            string masterPattern = $"{comments}|{strings}|{keywords}|{functionCall}|{numbers}|{operators}|{symbols}|{identifiers}";

            DataTable dt = new DataTable();
            dt.Columns.Add("Lexeme");
            dt.Columns.Add("Token Type");

            MatchCollection matches = Regex.Matches(inputString, masterPattern);
            List<Token> allTokens = new List<Token>();

            foreach (Match m in matches)
            {
                string lex = m.Value;
                string type = "";

                if (Regex.IsMatch(lex, comments)) type = "Comment";
                else if (Regex.IsMatch(lex, strings)) type = "String";
                else if (Regex.IsMatch(lex, keywords)) type = "Reserved Keyword";
                else if (Regex.IsMatch(lex, functionCall)) type = "Function Call";
                else if (Regex.IsMatch(lex, numbers)) type = "Number";
                else if (lex == ":=") type = "Assignment_Operator";
                else if (lex == "+" || lex == "-" || lex == "*" || lex == "/") type = "Arithmetic Operator";
                else if (lex == "<" || lex == ">" || lex == "=" || lex == "<>") type = "Condition Operator";
                else if (lex == "&&" || lex == "||") type = "Boolean Operator";
                else if (Regex.IsMatch(lex, identifiers)) type = "Identifier";
                else if (lex == "(") type = "Left Parenthesis";
                else if (lex == ")") type = "Right Parenthesis";
                else if (lex == "{") type = "Left Brace";
                else if (lex == "}") type = "Right Brace";
                else if (lex == ",") type = "Comma";
                else if (lex == ";") type = "Semicolon";
                else type = "Unknown";

                dt.Rows.Add(lex, type);
                allTokens.Add(new Token { Value = lex, Type = type });
            }

            dataGridView1.DataSource = dt;

            try
            {
                if (allTokens.Count > 0)
                {
                    TinyParser parser = new TinyParser(allTokens);
                    parser.ParseProgram();
                    MessageBox.Show("Success: Your Tiny code is grammatically correct!", "Compiler Result");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Syntax Error: " + ex.Message, "Compiler Error");
            }
        }
    }

    public class Token
    {
        public string Value { get; set; }
        public string Type { get; set; }
    }

    public class TinyParser
    {
        private List<Token> tokens;
        private int index = 0;
        private Token currentToken;

        public TinyParser(List<Token> tokens)
        {
            this.tokens = tokens;
            if (tokens.Count > 0)
                currentToken = tokens[index];
        }

        private void Match(string expected)
        {
            if (index < tokens.Count && (currentToken.Value == expected || currentToken.Type == expected))
            {
                index++;
                if (index < tokens.Count)
                    currentToken = tokens[index];
            }
            else
            {
                throw new Exception($"Expected '{expected}' but found '{(currentToken != null ? currentToken.Value : "EOF")}'");
            }
        }

        public void ParseProgram()
        {
            while (index < tokens.Count)
            {
                ParseStatement();
            }
        }

        private void ParseStatement()
        {
            if (index >= tokens.Count) return;

            if (currentToken.Value == "if") ParseIf();
            else if (currentToken.Value == "repeat") ParseRepeat();
            else if (currentToken.Value == "read") ParseRead();
            else if (currentToken.Value == "write") ParseWrite();
            else if (currentToken.Type == "Identifier") ParseAssignment();
            else if (currentToken.Value == "int" || currentToken.Value == "float" || currentToken.Value == "string") ParseDeclaration();
            else if (currentToken.Value == ";") Match(";");
            else throw new Exception($"Unexpected token '{currentToken.Value}'");
        }

        private void ParseDeclaration()
        {
            Match(currentToken.Value);
            Match("Identifier");
            while (index < tokens.Count && currentToken.Value == ",")
            {
                Match(",");
                Match("Identifier");
            }
            Match(";");
        }

        private void ParseAssignment()
        {
            Match("Identifier");
            Match("Assignment_Operator");
            ParseExpression();
            Match(";");
        }

        private void ParseIf()
        {
            Match("if");
            ParseCondition();
            Match("then");
            while (index < tokens.Count && currentToken.Value != "end" && currentToken.Value != "else" && currentToken.Value != "elseif")
                ParseStatement();

            if (index < tokens.Count && currentToken.Value == "elseif")
            {
                Match("elseif");
                ParseCondition();
                Match("then");
                ParseStatement();
            }
            if (index < tokens.Count && currentToken.Value == "else")
            {
                Match("else");
                while (index < tokens.Count && currentToken.Value != "end")
                    ParseStatement();
            }
            if (index < tokens.Count && currentToken.Value == "end") Match("end");
        }

        private void ParseRepeat()
        {
            Match("repeat");
            while (index < tokens.Count && currentToken.Value != "until")
                ParseStatement();
            Match("until");
            ParseCondition();
        }

        private void ParseRead()
        {
            Match("read");
            Match("Identifier");
            Match(";");
        }

        private void ParseWrite()
        {
            Match("write");
            ParseExpression();
            Match(";");
        }

        private void ParseCondition()
        {
            ParseExpression();
            Match("Condition Operator");
            ParseExpression();
        }

        private void ParseExpression()
        {
            ParseTerm();
            while (index < tokens.Count && (currentToken.Value == "+" || currentToken.Value == "-"))
            {
                Match(currentToken.Value);
                ParseTerm();
            }
        }

        private void ParseTerm()
        {
            ParseFactor();
            while (index < tokens.Count && (currentToken.Value == "*" || currentToken.Value == "/"))
            {
                Match(currentToken.Value);
                ParseFactor();
            }
        }

        private void ParseFactor()
        {
            if (currentToken.Type == "Identifier") Match("Identifier");
            else if (currentToken.Type == "Number") Match("Number");
            else if (currentToken.Type == "String") Match("String");
            else if (currentToken.Value == "(")
            {
                Match("(");
                ParseExpression();
                Match(")");
            }
        }
    }
}