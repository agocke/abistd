grammar Idl;

file
    : declaration* EOF
    ;

declaration
    : structDecl
    | fnDecl
    ;

structDecl
    : attribute* 'struct' IDENTIFIER '{' field* '}'
    ;

field
    : attribute* IDENTIFIER ':' type ';'
    ;

fnDecl
    : attribute* 'fn' IDENTIFIER '(' paramList? ')' ('->' type)? ';'
    ;

paramList
    : param (',' param)*
    ;

param
    : attribute* IDENTIFIER ':' type
    ;

type
    : IDENTIFIER
    | 'fn' '*' '(' paramList? ')' ('->' type)?
    ;

attribute
    : '[' IDENTIFIER ('(' attrArgList? ')')? ']'
    ;

attrArgList
    : attrArg (',' attrArg)*
    ;

attrArg
    : IDENTIFIER ':' literal
    | IDENTIFIER
    | literal
    ;

literal
    : STRING
    | NUMBER
    | BOOL
    ;

BOOL
    : 'true'
    | 'false'
    ;

IDENTIFIER
    : [a-zA-Z_] [a-zA-Z_0-9]*
    ;

STRING
    : '"' (~["\r\n])* '"'
    ;

NUMBER
    : '-'? [0-9]+ ('.' [0-9]+)?
    ;

WS
    : [ \t\r\n]+ -> skip
    ;

LINE_COMMENT
    : '//' ~[\r\n]* -> skip
    ;

BLOCK_COMMENT
    : '/*' .*? '*/' -> skip
    ;
