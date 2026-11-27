using Rynix_Compiler;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rynix_Compiler
{
    public class Node
    {
        public string Name;
        public List<Node> Children = new List<Node>();

        public Node(string name)
        {
            Name = name;
        }
    }
    public class Parser
    {
        private readonly List<Token> tokens = new List<Token>();
        private int pos;
        private int lastErrorPos;
        public Node root;

        public Node StartParsing(List<Token> tokenStream)
        {
            tokens.Clear();
            pos = 0;
            lastErrorPos = -1;
            if (tokenStream != null)
            {
                foreach (Token t in tokenStream)
                {
                    if (t.token_type == Token_Class.LineComment ||
                        t.token_type == Token_Class.MultiLineComment)
                        continue;

                    tokens.Add(t);
                }
            }

            root = Program();
            return root;
        }

        private bool AtEnd()
        {
            return pos >= tokens.Count;
        }
        private Node Consume()
        {
            if (AtEnd()) return new Node("<end of file>");
            Node leaf = new Node(tokens[pos].lex);
            pos++;
            return leaf;
        }
        private Node Match(Token_Class ExpectedToken)
        {
            if (!AtEnd())
            {
                if (ExpectedToken == tokens[pos].token_type)
                {
                    return Consume();
                }
                else
                {
                    ReportError("Parsing Error:Expected " + ExpectedToken.ToString() +
                        " and " + tokens[pos].token_type.ToString() + " found");
                    pos++;
                    return null;
                }
            }
            else
            {
                ReportError("Parsing Error:Expected " + ExpectedToken.ToString());
                return null;
            }
        }
        private void ReportError(string message)
        {
            if (pos == lastErrorPos) return;
            lastErrorPos = pos;
            Errors.Error_List.Add("Syntax Error (token #" + (pos + 1) + "): " + message );
        }
        Node Program()
        {
            Node program = new Node("Program");
            program.Children.Add(Items());
            return program;
        }

        Node Items()
        {
            Node items = new Node("Items");

            while (!AtEnd())
            {
                Token_Class t = tokens[pos].token_type;
                if (t == Token_Class.Fun || t == Token_Class.Class ||
                    t == Token_Class.Var || t == Token_Class.Val ||
                    t == Token_Class.If || t == Token_Class.While || t == Token_Class.For ||
                    t == Token_Class.Break || t == Token_Class.Continue ||
                    t == Token_Class.Print || t == Token_Class.Identifier ||
                    t == Token_Class.LBrace || t == Token_Class.Return)
                {
                    items.Children.Add(Item());
                }
                else
                {
                    ReportError("Unexpected token '" + tokens[pos].lex + "' in program");
                    pos++;
                }
            }

            return items;

        }
        private Node Item()
        {
            Node item = new Node("Item");
            Token_Class t = tokens[pos].token_type;

            if (t == Token_Class.Fun) item.Children.Add(FunDecl());
            else if (t == Token_Class.Class) item.Children.Add(ClassDecl());
            else item.Children.Add(Statement());

            return item;
        }
        private Node FunDecl()
        {
            Node funD = new Node("FunDecl");
            funD.Children.Add(Match(Token_Class.Fun));
            funD.Children.Add(Match(Token_Class.Identifier));
            funD.Children.Add(Match(Token_Class.LParen));
            funD.Children.Add(ParamsOpt());
            funD.Children.Add(Match(Token_Class.RParen));
            funD.Children.Add(Match(Token_Class.Colon));
            funD.Children.Add(type());
            funD.Children.Add(Block());
            return funD;
        }
        private Node ParamsOpt()
        {
            Node p = new Node("ParamsOpt");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Identifier)
            {
                p.Children.Add(Param());
                p.Children.Add(ParamsTail());
            }
            return p;
        }
        private Node ParamsTail()
        {
            Node p = new Node("ParamsTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Comma)
            {
                p.Children.Add(Match(Token_Class.Comma));
                p.Children.Add(Param());
                p.Children.Add(ParamsTail());
            }
            return p;
        }
        private Node Param()
        {
            Node p = new Node("Param");
            p.Children.Add(Match(Token_Class.Identifier));
            p.Children.Add(Match(Token_Class.Colon));
            p.Children.Add(type());
            return p;
        }
        private Node ClassDecl()
        {
            Node class_D = new Node("ClassDecl");
            class_D.Children.Add(Match(Token_Class.Class));
            class_D.Children.Add(Match(Token_Class.Identifier));
            class_D.Children.Add(Match(Token_Class.LBrace));
            class_D.Children.Add(ClassMembers());
            class_D.Children.Add(Match(Token_Class.RBrace));
            return class_D;
        }
        private Node ClassMembers()
        {
            Node class_mem = new Node("ClassMembers");
            while (!AtEnd() && tokens[pos].token_type != Token_Class.RBrace)
            {
                Token_Class t = tokens[pos].token_type;
                if (t == Token_Class.Var || t == Token_Class.Val ||
                    t == Token_Class.Fun || t == Token_Class.Init)
                {
                    class_mem.Children.Add(ClassMember());
                }
                else
                {
                    ReportError("Unexpected token '" + tokens[pos].lex + "' inside ClassMembers");
                    pos++;
                }
            }
            return class_mem;
        }
        private Node ClassMember()
        {
            Node c = new Node("ClassMember");
            Token_Class t = tokens[pos].token_type;

            if (t == Token_Class.Var || t == Token_Class.Val) c.Children.Add(VarDecl());
            else if (t == Token_Class.Fun) c.Children.Add(FunDecl());
            else if (t == Token_Class.Init) c.Children.Add(InitDecl());

            return c;
        }
        private Node InitDecl()
        {
            Node init_D = new Node("InitDecl");
            init_D.Children.Add(Match(Token_Class.Init));
            init_D.Children.Add(Match(Token_Class.LParen));
            init_D.Children.Add(ParamsOpt());
            init_D.Children.Add(Match(Token_Class.RParen));
            init_D.Children.Add(Block());
            return init_D;
        }
        private Node type()
        {
            Node Ty = new Node("Type");
            if (AtEnd())
            {
                ReportError("Expected a Type but found 'end of file'");
                return Ty;
            }

            Token_Class t = tokens[pos].token_type;
            if (t == Token_Class.Int || t == Token_Class.Float ||
                t == Token_Class.String || t == Token_Class.Bool ||
                t == Token_Class.Char || t == Token_Class.Void ||
                t == Token_Class.Identifier)
            {
                Ty.Children.Add(Consume());
            }
            else if (t == Token_Class.Array)
            {
                Ty.Children.Add(Consume());
                Ty.Children.Add(ArrayTypeTail());
            }
            else
            {
                ReportError("Expected Type and " + t.ToString() + " found");
                pos++;
            }

            return Ty;
        }
        private Node ArrayTypeTail()
        {
            Node type_tail = new Node("ArrayTypeTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Less)
            {
                type_tail.Children.Add(Match(Token_Class.Less));
                type_tail.Children.Add(type());
                type_tail.Children.Add(Match(Token_Class.Greater));
            }
            return type_tail;
        }
        private Node Block()
        {
            Node B = new Node("Block");
            B.Children.Add(Match(Token_Class.LBrace));
            B.Children.Add(Statements());
            B.Children.Add(Match(Token_Class.RBrace));
            return B;
        }
        private Node Statements()
        {
            Node Stmt = new Node("Statements");
            while (!AtEnd() && tokens[pos].token_type != Token_Class.RBrace)
            {
                Stmt.Children.Add(Statement());
            }
            return Stmt;
        }
        private Node Statement()
        {
            Node s = new Node("Statement");
            if (AtEnd()) return s;

            Token_Class t = tokens[pos].token_type;
            if (t == Token_Class.Var || t == Token_Class.Val) s.Children.Add(VarDecl());
            else if (t == Token_Class.If) s.Children.Add(IfStmt());
            else if (t == Token_Class.While) s.Children.Add(WhileStmt());
            else if (t == Token_Class.For) s.Children.Add(ForStmt());
            else if (t == Token_Class.Break) s.Children.Add(BreakStmt());
            else if (t == Token_Class.Continue) s.Children.Add(ContinueStmt());
            else if (t == Token_Class.Print) s.Children.Add(PrintStmt());
            else if (t == Token_Class.Identifier) s.Children.Add(IdStmt());
            else if (t == Token_Class.LBrace) s.Children.Add(Block());
            else if (t == Token_Class.Return) s.Children.Add(ReturnStmt());
            else
            {
                ReportError("Unexpected token '" + tokens[pos].lex + "' in statement");
                pos++;
            }

            return s;
        }
        private Node ReturnStmt()
        {
            Node ret = new Node("ReturnStmt");
            ret.Children.Add(Match(Token_Class.Return));
            ret.Children.Add(ExprOpt());
            return ret;
        }

        private Node ExprOpt()
        {
            Node opt = new Node("ExprOpt");
            if (!AtEnd() && StartsExpr(tokens[pos].token_type))
            {
                opt.Children.Add(Expr());
            }
            return opt;
        }
        private Node VarDecl()
        {
            Node decl = new Node("VarDecl");
            decl.Children.Add(VarKw());
            decl.Children.Add(Match(Token_Class.Identifier));
            decl.Children.Add(TypeOpt());
            decl.Children.Add(InitOpt());
            return decl;
        }

        private Node VarKw()
        {
            Node kw = new Node("VarKw");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Val)
                kw.Children.Add(Match(Token_Class.Val));
            else
                kw.Children.Add(Match(Token_Class.Var));
            return kw;
        }

        private Node TypeOpt()
        {
            Node tOpt = new Node("TypeOpt");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Colon)
            {
                tOpt.Children.Add(Match(Token_Class.Colon));
                tOpt.Children.Add(type());
            }
            return tOpt;
        }

        private Node InitOpt()
        {
            Node iOpt = new Node("InitOpt");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Assign)
            {
                iOpt.Children.Add(Match(Token_Class.Assign));
                iOpt.Children.Add(Expr());
            }
            return iOpt;
        }
        private Node IdStmt()
        {
            Node idStmt = new Node("IdStmt");
            idStmt.Children.Add(Match(Token_Class.Identifier));
            idStmt.Children.Add(PostfixList());
            idStmt.Children.Add(IdStmtTail());
            return idStmt;
        }
        private Node IdStmtTail()
        {
            Node tail = new Node("IdStmtTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Assign)
            {
                tail.Children.Add(Match(Token_Class.Assign));
                tail.Children.Add(Expr());
            }
            return tail;
        }
        private Node IfStmt()
        {
            Node ifNode = new Node("IfStmt");
            ifNode.Children.Add(Match(Token_Class.If));
            ifNode.Children.Add(Expr());
            ifNode.Children.Add(Block());
            ifNode.Children.Add(ElsePart());
            return ifNode;
        }
        private Node ElsePart()
        {
            Node elsePart = new Node("ElsePart");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Else)
            {
                elsePart.Children.Add(Match(Token_Class.Else));
                elsePart.Children.Add(ElseTail());
            }
            return elsePart;
        }
        private Node ElseTail()
        {
            Node tail = new Node("ElseTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.If)
                tail.Children.Add(IfStmt());
            else
                tail.Children.Add(Block());
            return tail;
        }
        private Node WhileStmt()
        {
            Node w = new Node("WhileStmt");
            w.Children.Add(Match(Token_Class.While));
            w.Children.Add(Expr());
            w.Children.Add(Block());
            return w;
        }
        private Node ForStmt()
        {
            Node f = new Node("ForStmt");
            f.Children.Add(Match(Token_Class.For));
            f.Children.Add(Match(Token_Class.Identifier));
            f.Children.Add(Match(Token_Class.In));
            f.Children.Add(Expr());
            f.Children.Add(RangeTail());
            f.Children.Add(Block());
            return f;
        }
        private Node RangeTail()
        {
            Node rTail = new Node("RangeTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Range)
            {
                rTail.Children.Add(Match(Token_Class.Range));
                rTail.Children.Add(Expr());
            }
            return rTail;
        }
        private Node BreakStmt()
        {
            Node b = new Node("BreakStmt");
            b.Children.Add(Match(Token_Class.Break));
            return b;
        }
        private Node ContinueStmt()
        {
            Node c = new Node("ContinueStmt");
            c.Children.Add(Match(Token_Class.Continue));
            return c;
        }
        private Node PrintStmt()
        {
            Node p = new Node("PrintStmt");
            p.Children.Add(Match(Token_Class.Print));
            p.Children.Add(Match(Token_Class.LParen));
            p.Children.Add(ArgsOpt());
            p.Children.Add(Match(Token_Class.RParen));
            return p;
        }
        private bool StartsExpr(Token_Class t)
        {
            return t == Token_Class.PlusOp || t == Token_Class.MinusOp ||
                    t == Token_Class.number || t == Token_Class.StringLiteral ||
                    t == Token_Class.CharLiteral || t == Token_Class.True ||
                    t == Token_Class.False || t == Token_Class.Null ||
                    t == Token_Class.Identifier || t == Token_Class.LParen ||
                    t == Token_Class.LBracket || t == Token_Class.New ||
                    t == Token_Class.Input;
        }
        private Node Expr()
        {
            Node exprNode = new Node("Expr");
            exprNode.Children.Add(AddExpr());
            exprNode.Children.Add(RelTail());
            return exprNode;
        }
        private Node RelTail()
        {
            Node tail = new Node("RelTail");
            if (!AtEnd() && IsRelOp(tokens[pos].token_type))
            {
                tail.Children.Add(RelOp());
                tail.Children.Add(AddExpr());
            }
            return tail;
        }

        private bool IsRelOp(Token_Class t)
        {
            return t == Token_Class.Less || t == Token_Class.Greater ||
                   t == Token_Class.Lessorequal || t == Token_Class.Greaterorequal ||
                   t == Token_Class.Equal || t == Token_Class.Notequal;
        }

        private Node RelOp()
        {
            Node op = new Node("RelOp");
            if (!AtEnd() && IsRelOp(tokens[pos].token_type))
                op.Children.Add(Match(tokens[pos].token_type));
            else
            {
                ReportError("Expected relational operator and " +
                (AtEnd() ? "end of file" : tokens[pos].token_type.ToString()) + " found");
                if (!AtEnd()) pos++;
            }
                
            return op;
        }
        private Node AddExpr()
        {
            Node add = new Node("AddExpr");
            add.Children.Add(Term());
            add.Children.Add(AddTail());
            return add;
        }
        private Node AddTail()
        {
            Node tail = new Node("AddTail");
            if (!AtEnd() && (tokens[pos].token_type == Token_Class.PlusOp || tokens[pos].token_type == Token_Class.MinusOp))
            {
                tail.Children.Add(Match(tokens[pos].token_type));
                tail.Children.Add(Term());
                tail.Children.Add(AddTail());
            }
            return tail;
        }
        private Node Term()
        {
            Node term = new Node("Term");
            term.Children.Add(Unary());
            term.Children.Add(TermTail());
            return term;
        }
        private Node TermTail()
        {
            Node tail = new Node("TermTail");
            if (!AtEnd())
            {
                Token_Class t = tokens[pos].token_type;
                if (t == Token_Class.MultiplyOp || t == Token_Class.DivideOp || t == Token_Class.ModulusOp)
                {
                    tail.Children.Add(Match(t));
                    tail.Children.Add(Unary());
                    tail.Children.Add(TermTail());
                }
            }
            return tail;
        }
        private Node Unary()
        {
            Node u = new Node("Unary");
            if (AtEnd())
            {
                ReportError("Expected expression and end of file found");
                return u;
            }

            Token_Class t = tokens[pos].token_type;
            if (t == Token_Class.PlusOp || t == Token_Class.MinusOp)
            {
                u.Children.Add(Match(t));
                u.Children.Add(Unary());
            }
            else
            {
                u.Children.Add(Primary());
                u.Children.Add(PostfixList());
            }
            return u;
        }
        private Node PostfixList()
        {
            Node list = new Node("PostfixList");
            if (!AtEnd() && IsPostfixStart(tokens[pos].token_type))
            {
                list.Children.Add(Postfix());
                list.Children.Add(PostfixList());
            }
            return list;
        }

        private bool IsPostfixStart(Token_Class t)
        {
            return t == Token_Class.LParen || t == Token_Class.LBracket ||
                   t == Token_Class.Dot;
        }
        private Node Postfix()
        {
            Node pf = new Node("Postfix");
            if (AtEnd())
            {
                ReportError("Expected postfix operator but found 'end of file'");
                return pf;
            }

            Token_Class t = tokens[pos].token_type;
            if (t == Token_Class.LParen)
            {
                pf.Children.Add(Match(Token_Class.LParen));
                pf.Children.Add(ArgsOpt());
                pf.Children.Add(Match(Token_Class.RParen));
            }
            else if (t == Token_Class.LBracket)
            {
                pf.Children.Add(Match(Token_Class.LBracket));
                pf.Children.Add(Expr());
                pf.Children.Add(Match(Token_Class.RBracket));
            }
            else if (t == Token_Class.Dot)
            {
                pf.Children.Add(Match(Token_Class.Dot));
                pf.Children.Add(Match(Token_Class.Identifier));
            }
            else
            {
                ReportError("Expected postfix operator and " + t.ToString() + " found");
                pos++;
            }
            return pf;
        }
        private Node Primary()
        {
            Node prim = new Node("Primary");
            if (AtEnd())
            {
                ReportError("Expected primary expression but found 'end of file'");
                return prim;
            }
            Token_Class t = tokens[pos].token_type;
            if (t == Token_Class.number || t == Token_Class.StringLiteral ||
                t == Token_Class.CharLiteral || t == Token_Class.True ||
                t == Token_Class.False || t == Token_Class.Null ||
                t == Token_Class.Identifier)
            {
                prim.Children.Add(Match(t));
            }
            else if (t == Token_Class.LParen)
            {
                prim.Children.Add(Match(Token_Class.LParen));
                prim.Children.Add(Expr());
                prim.Children.Add(Match(Token_Class.RParen));
            }
            else if (t == Token_Class.LBracket)
            {
                prim.Children.Add(Match(Token_Class.LBracket));
                prim.Children.Add(ArgsOpt());
                prim.Children.Add(Match(Token_Class.RBracket));
            }
            else if (t == Token_Class.New)
            {
                prim.Children.Add(Match(Token_Class.New));
                prim.Children.Add(Match(Token_Class.Identifier));
                prim.Children.Add(Match(Token_Class.LParen));
                prim.Children.Add(ArgsOpt());
                prim.Children.Add(Match(Token_Class.RParen));
            }
            else if (t == Token_Class.Input)
            {
                prim.Children.Add(Match(Token_Class.Input));
                prim.Children.Add(Match(Token_Class.LParen));
                prim.Children.Add(Match(Token_Class.RParen));
            }
            else
            {
                ReportError("Unexpected token '" + t.ToString() + "' in primary expression");
                pos++;
            }

            return prim;
        }
        private Node ArgsOpt()
        {
            Node args = new Node("ArgsOpt");
            if (!AtEnd() && StartsExpr(tokens[pos].token_type))
            {
                args.Children.Add(Expr());
                args.Children.Add(ArgsTail());
            }
            return args;
        }
        private Node ArgsTail()
        {
            Node tail = new Node("ArgsTail");
            if (!AtEnd() && tokens[pos].token_type == Token_Class.Comma)
            {
                tail.Children.Add(Match(Token_Class.Comma));
                tail.Children.Add(Expr());
                tail.Children.Add(ArgsTail());
            }
            return tail;
        }
        public static TreeNode PrintParseTree(Node root)
        {
            TreeNode tree = new TreeNode("Parse Tree");
            TreeNode treeRoot = PrintTree(root);
            if (treeRoot != null)
                tree.Nodes.Add(treeRoot);
            return tree;
        }
        static TreeNode PrintTree(Node root)
        {
            if (root == null || root.Name == null)
                return null;
            TreeNode tree = new TreeNode(root.Name);
            if (root.Children.Count == 0)
                return tree;
            foreach (Node child in root.Children)
            {
                if (child == null)
                    continue;
                tree.Nodes.Add(PrintTree(child));
            }
            return tree;
        }



    }
}
