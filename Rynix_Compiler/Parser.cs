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
        public List<Node> children = new List<Node>();
        public string name;

        public Node(string name)
        {
            this.name = name;
        }
    }

    public static class ParseErrors
    {
        public static List<string> Error_List = new List<string>();
    }

    public class Parser
    {
        int Token_Index = 0;
        List<Token> Token_stream;
        public Node root;

        bool IsAtEnd()
        {
            return Token_stream == null || Token_Index >= Token_stream.Count;
        }

        bool Is(Token_Class token)
        {
            return !IsAtEnd() && Token_stream[Token_Index].token_type == token;
        }

        bool IsAny(params Token_Class[] tokens)
        {
            foreach (Token_Class token in tokens)
            {
                if (Is(token))
                    return true;
            }

            return false;
        }

        Token_Class? CurrentToken()
        {
            if (IsAtEnd())
                return null;

            return Token_stream[Token_Index].token_type;
        }

        void ReportError(string message)
        {
            if (IsAtEnd())
            {
                ParseErrors.Error_List.Add("Parsing Error: " + message + " (Unexpected end of input.)");
            }
            else
            {
                Token current = Token_stream[Token_Index];

                ParseErrors.Error_List.Add("Parsing Error at line " + current.line +", column " + current.col +": " + message +". Found " + current.token_type + " ('" + current.lex + "').");
            }
        }

        void SkipUnexpected(string context)
        {
            if (IsAtEnd())
                return;

            ReportError("Unexpected token in " + context);

            Token_Index++;
        }

        
        bool IsPrimitiveTypeStart()
        {
            return IsAny(
                Token_Class.KW_INT,
                Token_Class.KW_FLOAT,
                Token_Class.KW_STRING,
                Token_Class.KW_BOOL,
                Token_Class.KW_CHAR,
                Token_Class.KW_VOID
            );
        }

        bool IsTypeStart()
        {
            return IsPrimitiveTypeStart() ||
                   IsAny(
                       Token_Class.KW_ARRAY,
                       Token_Class.Identifier
                   );
        }

        bool IsStatementStart()
        {
            return IsAny(
                Token_Class.KW_VAR,
                Token_Class.KW_VAL,
                Token_Class.KW_IF,
                Token_Class.KW_WHILE,
                Token_Class.KW_FOR,
                Token_Class.KW_RETURN,
                Token_Class.KW_PRINT,
                Token_Class.KW_BREAK,
                Token_Class.KW_CONTINUE,
                Token_Class.Identifier
            );
        }

        bool IsTopDeclStart()
        {
            return IsAny(
                Token_Class.KW_FUN,
                Token_Class.KW_CLASS
            ) || IsStatementStart();
        }

        bool IsExpressionStart()
        {
            return Is(Token_Class.Minus) ||
                   IsPrimaryExpressionStart();
        }

        bool IsPrimaryExpressionStart()
        {
            return IsAny(
                Token_Class.IntLiteral,
                Token_Class.FloatLiteral,
                Token_Class.StringLiteral,
                Token_Class.CharLiteral,
                Token_Class.KW_TRUE,
                Token_Class.KW_FALSE,
                Token_Class.KW_NULL,
                Token_Class.Identifier,
                Token_Class.LBracket,
                Token_Class.KW_NEW,
                Token_Class.KW_INPUT,
                Token_Class.LParen
            );
        }

        bool IsRelOp()
        {
            return IsAny(
                Token_Class.Equal,
                Token_Class.NotEqual,
                Token_Class.LessThan,
                Token_Class.GreaterThan,
                Token_Class.LessEqual,
                Token_Class.GreaterEqual
            );
        }

        bool IsAddOp()
        {
            return IsAny(
                Token_Class.Plus,
                Token_Class.Minus
            );
        }

        bool IsMulOp()
        {
            return IsAny(
                Token_Class.Multiply,
                Token_Class.Divide,
                Token_Class.Modulus
            );
        }

        
        bool IsStatementFollow()
        {
            return IsAtEnd() ||
                   Is(Token_Class.RBrace) ||
                   IsTopDeclStart();
        }

       
        bool IsVarDeclFollow()
        {
            return IsStatementFollow() ||
                   Is(Token_Class.KW_INIT);
        }

        bool IsExpressionFollow()
        {
            return IsStatementFollow() ||
                   IsAny(
                       Token_Class.LBrace,
                       Token_Class.RParen,
                       Token_Class.RBracket,
                       Token_Class.Comma
                   );
        }

        bool IsRelRestFollow()
        {
            return IsExpressionFollow();
        }

        bool IsAddRestFollow()
        {
            return IsRelOp() ||
                   IsExpressionFollow() ||
                   Is(Token_Class.Range);
        }

        bool IsMulRestFollow()
        {
            return IsAddRestFollow() ||
                   IsAddOp();
        }

        bool IsPostfixTailFollow()
        {
            return IsExpressionFollow() ||
                   IsRelOp() ||
                   IsAddOp() ||
                   IsMulOp() ||
                   Is(Token_Class.Assign) ||
                   Is(Token_Class.Range);
        }

   
        public Node Start_Parsing(List<Token> Token_stream)
        {
            this.Token_stream = Token_stream;
            this.Token_Index = 0;
            ParseErrors.Error_List.Clear();
            root = Program();

            while (!IsAtEnd())
            {
                SkipUnexpected("Program");
            }

            return root;
        }

       

        Node Program()
        {
            Node program = new Node("Program");

            program.children.Add(DeclList());

            return program;
        }

        Node DeclList()
        {
            Node declList = new Node("DeclList");

            if (IsTopDeclStart())
            {
                declList.children.Add(TopDecl());
                declList.children.Add(DeclList());
            }
            else if (IsAtEnd())
            {
                // epsilon: FOLLOW(DeclList) = EOF
                declList.children.Add(new Node("epsilon"));
                return declList;
            }
            else
            {
                SkipUnexpected("DeclList");

                declList.children.Add(DeclList());
            }

            return declList;
        }


        Node TopDecl()
        {
            Node topDecl = new Node("TopDecl");

            if (Is(Token_Class.KW_FUN))
            {
                topDecl.children.Add(FunDecl());
            }
            else if (Is(Token_Class.KW_CLASS))
            {
                topDecl.children.Add(ClassDecl());
            }
            else if (IsStatementStart())
            {
                topDecl.children.Add(Stmt());
            }
            else
            {
                ReportError("Expected a top-level declaration");

                if (!IsAtEnd())
                    Token_Index++;
            }

            return topDecl;
        }

        Node Type()
        {
            Node type = new Node("Type");

            if (IsPrimitiveTypeStart())
            {
                type.children.Add(PrimitiveType());
            }
            else if (Is(Token_Class.KW_ARRAY))
            {
                type.children.Add(ArrayType());
            }
            else if (Is(Token_Class.Identifier))
            {
                type.children.Add(match(Token_Class.Identifier));
            }
            else
            {
                ReportError("Expected a type");
            }

            return type;
        }


        Node PrimitiveType()
        {
            Node primitiveType = new Node("PrimitiveType");

            if (IsPrimitiveTypeStart())
            {
                primitiveType.children.Add(
                    match(CurrentToken().Value)
                );
            }
            else
            {
                ReportError("Expected a primitive type");
            }

            return primitiveType;
        }


        Node ArrayType()
        {
            Node arrayType = new Node("ArrayType");

            arrayType.children.Add(match(Token_Class.KW_ARRAY));
            arrayType.children.Add(match(Token_Class.LessThan));
            arrayType.children.Add(Type());
            arrayType.children.Add(match(Token_Class.GreaterThan));

            return arrayType;
        }


        Node VarDecl()
        {
            Node varDecl = new Node("VarDecl");

            varDecl.children.Add(match(Token_Class.KW_VAR));
            varDecl.children.Add(match(Token_Class.Identifier));
            varDecl.children.Add(VarTail());

            return varDecl;
        }

   
        Node VarTail()
        {
            Node varTail = new Node("VarTail");

            if (Is(Token_Class.Colon))
            {
                varTail.children.Add(match(Token_Class.Colon));
                varTail.children.Add(Type());
                varTail.children.Add(OptInit());
            }
            else if (Is(Token_Class.Assign))
            {
                varTail.children.Add(match(Token_Class.Assign));
                varTail.children.Add(Expr());
            }
            else
            {
                ReportError("Expected ':' or '=' in VarTail");
            }

            return varTail;
        }


        Node OptInit()
        {
            Node optInit = new Node("OptInit");

            if (Is(Token_Class.Assign))
            {
                optInit.children.Add(match(Token_Class.Assign));
                optInit.children.Add(Expr());
            }
            else if (IsVarDeclFollow())
            {
                // epsilon
                optInit.children.Add(new Node("epsilon"));
                return optInit;
            }
            else
            {
                ReportError(
                    "Expected '=' or a valid VarDecl follower"
                );
            }

            return optInit;
        }

        Node ConstDecl()
        {
            Node constDecl = new Node("ConstDecl");

            constDecl.children.Add(match(Token_Class.KW_VAL));
            constDecl.children.Add(match(Token_Class.Identifier));
            constDecl.children.Add(OptType());
            constDecl.children.Add(match(Token_Class.Assign));
            constDecl.children.Add(Expr());

            return constDecl;
        }


        Node OptType()
        {
            Node optType = new Node("OptType");

            if (Is(Token_Class.Colon))
            {
                optType.children.Add(match(Token_Class.Colon));
                optType.children.Add(Type());
            }
            else if (Is(Token_Class.Assign))
            {
                // epsilon
                optType.children.Add(new Node("epsilon"));
                return optType;
            }
            else
            {
                ReportError("Expected ':' or '=' in OptType");
            }

            return optType;
        }

    
        Node FunDecl()
        {
            Node funDecl = new Node("FunDecl");

            funDecl.children.Add(match(Token_Class.KW_FUN));
            funDecl.children.Add(match(Token_Class.Identifier));
            funDecl.children.Add(match(Token_Class.LParen));
            funDecl.children.Add(OptParamList());
            funDecl.children.Add(match(Token_Class.RParen));
            funDecl.children.Add(OptReturnType());
            funDecl.children.Add(Block());

            return funDecl;
        }


        Node OptParamList()
        {
            Node optParamList = new Node("OptParamList");

            if (Is(Token_Class.Identifier))
            {
                optParamList.children.Add(ParamList());
            }
            else if (Is(Token_Class.RParen))
            {
                // epsilon
                optParamList.children.Add(new Node("epsilon"));
                return optParamList; 
            }
            else
            {
                ReportError("Expected a parameter or ')' ");
            }

            return optParamList;
        }

        Node ParamList()
        {
            Node paramList = new Node("ParamList");

            paramList.children.Add(Param());
            paramList.children.Add(ParamRest());

            return paramList;
        }


        Node ParamRest()
        {
            Node paramRest = new Node("ParamRest");

            if (Is(Token_Class.Comma))
            {
                paramRest.children.Add(match(Token_Class.Comma));
                paramRest.children.Add(Param());
                paramRest.children.Add(ParamRest());
            }
            else if (Is(Token_Class.RParen))
            {
                // epsilon
                paramRest.children.Add(new Node("epsilon"));
                return paramRest;
            }
            else
            {
                ReportError("Expected ',' or ')' in ParamRest");
            }

            return paramRest;
        }


        Node Param()
        {
            Node param = new Node("Param");

            param.children.Add(match(Token_Class.Identifier));
            param.children.Add(match(Token_Class.Colon));
            param.children.Add(Type());

            return param;
        }

        Node OptReturnType()
        {
            Node optReturnType = new Node("OptReturnType");

            if (Is(Token_Class.Colon))
            {
                optReturnType.children.Add(match(Token_Class.Colon));
                optReturnType.children.Add(Type());
            }
            else if (Is(Token_Class.LBrace))
            {
                // epsilon
                optReturnType.children.Add(new Node("epsilon"));
                return optReturnType;
            }
            else
            {
                ReportError("Expected ':' or '{' in OptReturnType");
            }

            return optReturnType;
        }

 
        Node ClassDecl()
        {
            Node classDecl = new Node("ClassDecl");

            classDecl.children.Add(match(Token_Class.KW_CLASS));
            classDecl.children.Add(match(Token_Class.Identifier));
            classDecl.children.Add(match(Token_Class.LBrace));
            classDecl.children.Add(ClassBody());
            classDecl.children.Add(match(Token_Class.RBrace));

            return classDecl;
        }


        Node ClassBody()
        {
            Node classBody = new Node("ClassBody");

            if (IsAny(
                Token_Class.KW_VAR,
                Token_Class.KW_VAL,
                Token_Class.KW_FUN,
                Token_Class.KW_INIT))
            {
                classBody.children.Add(Member());
                classBody.children.Add(ClassBody());
            }
            else if (Is(Token_Class.RBrace))
            {
                // epsilon
                classBody.children.Add(new Node("epsilon"));
                return classBody;
            }
            else if (IsAtEnd())
            {
                ReportError("Expected '}' to close ClassBody");
            }
            else
            {
                SkipUnexpected("ClassBody");

                classBody.children.Add(ClassBody());
            }

            return classBody;
        }

        Node Member()
        {
            Node member = new Node("Member");

            if (Is(Token_Class.KW_VAR))
            {
                member.children.Add(VarDecl());
            }
            else if (Is(Token_Class.KW_VAL))
            {
                member.children.Add(ConstDecl());
            }
            else if (Is(Token_Class.KW_FUN))
            {
                member.children.Add(FunDecl());
            }
            else if (Is(Token_Class.KW_INIT))
            {
                member.children.Add(InitDecl());
            }
            else
            {
                ReportError("Expected a class member");

                if (!IsAtEnd())
                    Token_Index++;
            }

            return member;
        }


        Node InitDecl()
        {
            Node initDecl = new Node("InitDecl");

            initDecl.children.Add(match(Token_Class.KW_INIT));
            initDecl.children.Add(match(Token_Class.LParen));
            initDecl.children.Add(OptParamList());
            initDecl.children.Add(match(Token_Class.RParen));
            initDecl.children.Add(Block());

            return initDecl;
        }



        Node Block()
        {
            Node block = new Node("Block");

            block.children.Add(match(Token_Class.LBrace));
            block.children.Add(StmtList());
            block.children.Add(match(Token_Class.RBrace));

            return block;
        }

        Node StmtList()
        {
            Node stmtList = new Node("StmtList");

            if (IsStatementStart())
            {
                stmtList.children.Add(Stmt());
                stmtList.children.Add(StmtList());
            }
            else if (Is(Token_Class.RBrace))
            {
                // epsilon
                stmtList.children.Add(new Node("epsilon"));
                return stmtList;
            }
            else if (IsAtEnd())
            {
                ReportError("Expected '}' to close the statement block");
            }
            else
            {
                SkipUnexpected("StmtList");

                stmtList.children.Add(StmtList());
            }

            return stmtList;
        }


        Node Stmt()
        {
            Node stmt = new Node("Stmt");

            if (Is(Token_Class.KW_VAR))
            {
                stmt.children.Add(VarDecl());
            }
            else if (Is(Token_Class.KW_VAL))
            {
                stmt.children.Add(ConstDecl());
            }
            else if (Is(Token_Class.KW_IF))
            {
                stmt.children.Add(IfStmt());
            }
            else if (Is(Token_Class.KW_WHILE))
            {
                stmt.children.Add(WhileStmt());
            }
            else if (Is(Token_Class.KW_FOR))
            {
                stmt.children.Add(ForStmt());
            }
            else if (Is(Token_Class.KW_RETURN))
            {
                stmt.children.Add(ReturnStmt());
            }
            else if (Is(Token_Class.KW_PRINT))
            {
                stmt.children.Add(PrintStmt());
            }
            else if (Is(Token_Class.KW_BREAK))
            {
                stmt.children.Add(BreakStmt());
            }
            else if (Is(Token_Class.KW_CONTINUE))
            {
                stmt.children.Add(ContinueStmt());
            }
            else if (Is(Token_Class.Identifier))
            {
                stmt.children.Add(IdStmt());
            }
            else
            {
                ReportError("Expected a statement");

                if (!IsAtEnd())
                    Token_Index++;
            }

            return stmt;
        }


        Node IfStmt()
        {
            Node ifStmt = new Node("IfStmt");

            ifStmt.children.Add(match(Token_Class.KW_IF));
            ifStmt.children.Add(Expr());
            ifStmt.children.Add(Block());
            ifStmt.children.Add(OptElse());

            return ifStmt;
        }

        Node OptElse()
        {
            Node optElse = new Node("OptElse");

            if (Is(Token_Class.KW_ELSE))
            {
                optElse.children.Add(match(Token_Class.KW_ELSE));
                optElse.children.Add(Block());
            }
            else if (IsStatementFollow())
            {
                // epsilon
                optElse.children.Add(new Node("epsilon"));
                return optElse;
            }
            else
            {
                ReportError("Expected 'else' or a valid statement follower");
            }

            return optElse;
        }


        Node WhileStmt()
        {
            Node whileStmt = new Node("WhileStmt");

            whileStmt.children.Add(match(Token_Class.KW_WHILE));
            whileStmt.children.Add(Expr());
            whileStmt.children.Add(Block());

            return whileStmt;
        }


        Node ForStmt()
        {
            Node forStmt = new Node("ForStmt");

            forStmt.children.Add(match(Token_Class.KW_FOR));
            forStmt.children.Add(match(Token_Class.Identifier));
            forStmt.children.Add(match(Token_Class.KW_IN));
            forStmt.children.Add(AddExpr());
            forStmt.children.Add(OptRange());
            forStmt.children.Add(Block());

            return forStmt;
        }


        Node OptRange()
        {
            Node optRange = new Node("OptRange");

            if (Is(Token_Class.Range))
            {
                optRange.children.Add(match(Token_Class.Range));
                optRange.children.Add(AddExpr());
            }
            else if (Is(Token_Class.LBrace))
            {
                // epsilon
                optRange.children.Add(new Node("epsilon"));
                return optRange;
            }
            else
            {
                ReportError("Expected '..' or '{' in OptRange");
            }

            return optRange;
        }



        Node ReturnStmt()
        {
            Node returnStmt = new Node("ReturnStmt");

            returnStmt.children.Add(match(Token_Class.KW_RETURN));
            returnStmt.children.Add(OptExpr());

            return returnStmt;
        }


        Node OptExpr()
        {
            Node optExpr = new Node("OptExpr");

            if (IsExpressionStart())
            {
                optExpr.children.Add(Expr());
            }
            else if (IsStatementFollow())
            {
                // epsilon
                optExpr.children.Add(new Node("epsilon"));
                return optExpr;
            }
            else
            {
                ReportError("Expected an expression or a valid return follower");
            }

            return optExpr;
        }


        Node PrintStmt()
        {
            Node printStmt = new Node("PrintStmt");

            printStmt.children.Add(match(Token_Class.KW_PRINT));
            printStmt.children.Add(match(Token_Class.LParen));
            printStmt.children.Add(Expr());
            printStmt.children.Add(match(Token_Class.RParen));

            return printStmt;
        }



        Node BreakStmt()
        {
            Node breakStmt = new Node("BreakStmt");

            breakStmt.children.Add(match(Token_Class.KW_BREAK));

            return breakStmt;
        }

        Node ContinueStmt()
        {
            Node continueStmt = new Node("ContinueStmt");

            continueStmt.children.Add(match(Token_Class.KW_CONTINUE));

            return continueStmt;
        }


        Node IdStmt()
        {
            Node idStmt = new Node("IdStmt");

            idStmt.children.Add(match(Token_Class.Identifier));
            idStmt.children.Add(PostfixTail());
            idStmt.children.Add(OptAssign());

            return idStmt;
        }

        Node OptAssign()
        {
            Node optAssign = new Node("OptAssign");

            if (Is(Token_Class.Assign))
            {
                optAssign.children.Add(match(Token_Class.Assign));
                optAssign.children.Add(Expr());
            }
            else if (IsStatementFollow())
            {
                // epsilon
                optAssign.children.Add(new Node("epsilon"));
                return optAssign;
            }
            else
            {
                ReportError("Expected '=' or a valid statement follower");
            }

            return optAssign;
        }

        Node Expr()
        {
            Node expr = new Node("Expr");

            expr.children.Add(RelExpr());

            return expr;
        }


        Node RelExpr()
        {
            Node relExpr = new Node("RelExpr");

            relExpr.children.Add(AddExpr());
            relExpr.children.Add(RelRest());

            return relExpr;
        }


        Node RelRest()
        {
            Node relRest = new Node("RelRest");

            if (IsRelOp())
            {
                relRest.children.Add(RelOp());
                relRest.children.Add(AddExpr());
                relRest.children.Add(RelRest());
            }
            else if (IsRelRestFollow())
            {
                // epsilon
                relRest.children.Add(new Node("epsilon"));
                return relRest;
            }
            else
            {
                ReportError("Expected a relational operator or valid expression follower");
            }

            return relRest;
        }


        Node RelOp()
        {
            Node relOp = new Node("RelOp");

            if (IsRelOp())
            {
                relOp.children.Add(match(CurrentToken().Value));
            }
            else
            {
                ReportError("Expected a relational operator");
            }

            return relOp;
        }


        Node AddExpr()
        {
            Node addExpr = new Node("AddExpr");

            addExpr.children.Add(MulExpr());
            addExpr.children.Add(AddRest());

            return addExpr;
        }

        Node AddRest()
        {
            Node addRest = new Node("AddRest");

            if (IsAddOp())
            {
                addRest.children.Add(AddOp());
                addRest.children.Add(MulExpr());
                addRest.children.Add(AddRest());
            }
            else if (IsAddRestFollow())
            {
                // epsilon
                addRest.children.Add(new Node("epsilon"));
                return addRest;
            }
            else
            {
                ReportError("Expected '+' or '-' or a valid AddRest follower");
            }

            return addRest;
        }

        Node AddOp()
        {
            Node addOp = new Node("AddOp");

            if (IsAddOp())
            {
                addOp.children.Add(match(CurrentToken().Value));
            }
            else
            {
                ReportError("Expected '+' or '-'");
            }

            return addOp;
        }


        Node MulExpr()
        {
            Node mulExpr = new Node("MulExpr");

            mulExpr.children.Add(UnaryExpr());
            mulExpr.children.Add(MulRest());

            return mulExpr;
        }


        Node MulRest()
        {
            Node mulRest = new Node("MulRest");

            if (IsMulOp())
            {
                mulRest.children.Add(MulOp());
                mulRest.children.Add(UnaryExpr());
                mulRest.children.Add(MulRest());
            }
            else if (IsMulRestFollow())
            {
                // epsilon
                mulRest.children.Add(new Node("epsilon"));
                return mulRest;
            }
            else
            {
                ReportError("Expected '*', '/' or '%' or a valid MulRest follower");
            }

            return mulRest;
        }

        private Node MulOp()
        {
            Node mulOp = new Node("MulOp");

            if (IsMulOp())
            {
                mulOp.children.Add(match(CurrentToken().Value));
            }
            else
            {
                ReportError("Expected '*', '/' or '%'");
            }

            return mulOp;
        }


        Node UnaryExpr()
        {
            Node unaryExpr = new Node("UnaryExpr");

            if (Is(Token_Class.Minus))
            {
                unaryExpr.children.Add(match(Token_Class.Minus));
                unaryExpr.children.Add(UnaryExpr());
            }
            else if (IsPrimaryExpressionStart())
            {
                unaryExpr.children.Add(PrimaryExpr());
            }
            else
            {
                ReportError("Expected a unary expression");
            }

            return unaryExpr;
        }

        Node PrimaryExpr()
        {
            Node primaryExpr = new Node("PrimaryExpr");

            switch (CurrentToken())
            {
                case Token_Class.IntLiteral:
                    primaryExpr.children.Add(
                        match(Token_Class.IntLiteral));
                    break;

                case Token_Class.FloatLiteral:
                    primaryExpr.children.Add(
                        match(Token_Class.FloatLiteral));
                    break;

                case Token_Class.StringLiteral:
                    primaryExpr.children.Add(
                        match(Token_Class.StringLiteral));
                    break;

                case Token_Class.CharLiteral:
                    primaryExpr.children.Add(
                        match(Token_Class.CharLiteral));
                    break;

                case Token_Class.KW_TRUE:
                    primaryExpr.children.Add(
                        match(Token_Class.KW_TRUE));
                    break;

                case Token_Class.KW_FALSE:
                    primaryExpr.children.Add(
                        match(Token_Class.KW_FALSE));
                    break;

                case Token_Class.KW_NULL:
                    primaryExpr.children.Add(
                        match(Token_Class.KW_NULL));
                    break;

                case Token_Class.Identifier:
                    primaryExpr.children.Add(
                        match(Token_Class.Identifier));
                    primaryExpr.children.Add(PostfixTail());
                    break;

                case Token_Class.LBracket:
                    primaryExpr.children.Add(ArrayLiteral());
                    break;

                case Token_Class.KW_NEW:
                    primaryExpr.children.Add(
                        match(Token_Class.KW_NEW));
                    primaryExpr.children.Add(
                        match(Token_Class.Identifier));
                    primaryExpr.children.Add(
                        match(Token_Class.LParen));
                    primaryExpr.children.Add(OptArgList());
                    primaryExpr.children.Add(
                        match(Token_Class.RParen));
                    break;

                case Token_Class.KW_INPUT:
                    primaryExpr.children.Add(
                        match(Token_Class.KW_INPUT));
                    primaryExpr.children.Add(
                        match(Token_Class.LParen));
                    primaryExpr.children.Add(
                        match(Token_Class.RParen));
                    break;

                case Token_Class.LParen:
                    primaryExpr.children.Add(
                        match(Token_Class.LParen));
                    primaryExpr.children.Add(Expr());
                    primaryExpr.children.Add(
                        match(Token_Class.RParen));
                    break;

                default:
                    ReportError("Expected a primary expression");
                    break;
            }

            return primaryExpr;
        }


        Node ArrayLiteral()
        {
            Node arrayLiteral = new Node("ArrayLiteral");

            arrayLiteral.children.Add(match(Token_Class.LBracket));
            arrayLiteral.children.Add(OptArgList());
            arrayLiteral.children.Add(match(Token_Class.RBracket));

            return arrayLiteral;
        }


        Node PostfixTail()
        {
            Node postfixTail = new Node("PostfixTail");

            if (IsAny(
                Token_Class.LParen,
                Token_Class.LBracket,
                Token_Class.Dot))
            {
                postfixTail.children.Add(PostfixOp());
                postfixTail.children.Add(PostfixTail());
            }
            else if (IsPostfixTailFollow())
            {
                // epsilon
                postfixTail.children.Add(new Node("epsilon"));
                return postfixTail;
            }
            else
            {
                ReportError("Expected a postfix operator or valid PostfixTail follower");
            }

            return postfixTail;
        }


        Node PostfixOp()
        {
            Node postfixOp = new Node("PostfixOp");

            if (Is(Token_Class.LParen))
            {
                postfixOp.children.Add(match(Token_Class.LParen));
                postfixOp.children.Add(OptArgList());
                postfixOp.children.Add(match(Token_Class.RParen));
            }
            else if (Is(Token_Class.LBracket))
            {
                postfixOp.children.Add(match(Token_Class.LBracket));
                postfixOp.children.Add(Expr());
                postfixOp.children.Add(match(Token_Class.RBracket));
            }
            else if (Is(Token_Class.Dot))
            {
                postfixOp.children.Add(match(Token_Class.Dot));
                postfixOp.children.Add(match(Token_Class.Identifier));
            }
            else
            {
                ReportError("Expected a postfix operator");
            }

            return postfixOp;
        }


        Node OptArgList()
        {
            Node optArgList = new Node("OptArgList");

            if (IsExpressionStart())
            {
                optArgList.children.Add(ArgList());
            }
            else if (IsAny(Token_Class.RParen,Token_Class.RBracket))
            {
                // epsilon
                optArgList.children.Add(new Node("epsilon"));
                return optArgList;
            }
            else
            {
                ReportError("Expected an argument or a closing bracket");
            }

            return optArgList;
        }

        Node ArgList()
        {
            Node argList = new Node("ArgList");

            argList.children.Add(Expr());
            argList.children.Add(ArgRest());

            return argList;
        }

        Node ArgRest()
        {
            Node argRest = new Node("ArgRest");

            if (Is(Token_Class.Comma))
            {
                argRest.children.Add(match(Token_Class.Comma));
                argRest.children.Add(Expr());
                argRest.children.Add(ArgRest());
            }
            else if (IsAny(Token_Class.RParen,Token_Class.RBracket))
            {
                // epsilon
                argRest.children.Add(new Node("epsilon"));
                return argRest;
            }
            else
            {
                ReportError("Expected ',' or a closing bracket in ArgRest");
            }

            return argRest;
        }

        public Node match(Token_Class expected_token)
        {
            if (Is(expected_token))
            {
                string lexeme = Token_stream[Token_Index].lex;
                Token_Index++;
                Node terminal = new Node(lexeme);

                return terminal;
            }

            ReportError("Expected " + expected_token);

            return new Node(expected_token + " (missing)");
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
            if (root == null || root.name == null)
                return null;
            TreeNode tree = new TreeNode(root.name);
            if (root.children.Count == 0)
                return tree;
            foreach (Node child in root.children)
            {
                if (child == null)
                    continue;
                tree.Nodes.Add(PrintTree(child));
            }
            return tree;
        }
    }
}
