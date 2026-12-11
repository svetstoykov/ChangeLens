(function_definition declarator: (_) @symbol.declarator) @symbol.function
(declaration declarator: (_) @symbol.declarator) @symbol.function
(class_specifier name: (type_identifier) @symbol.name) @symbol.type
(struct_specifier name: (type_identifier) @symbol.name) @symbol.type
(union_specifier name: (type_identifier) @symbol.name) @symbol.type
(enum_specifier name: (type_identifier) @symbol.name) @symbol.type
(type_definition declarator: (_) @symbol.declarator) @symbol.type
(alias_declaration name: (type_identifier) @symbol.name) @symbol.type
(field_declaration declarator: (_) @symbol.declarator) @symbol.field
(namespace_definition name: [(namespace_identifier) (nested_namespace_specifier)] @symbol.name) @symbol.module
(preproc_function_def name: (identifier) @symbol.name) @symbol.constant
(enumerator name: (identifier) @symbol.name) @symbol.constant
(function_definition
  declarator: (function_declarator
    declarator: (identifier) @test.callee
    parameters: (parameter_list) @test.name)) @test.declaration
(expression_statement
  (call_expression
    function: (identifier) @test.callee
    arguments: (argument_list . (string_literal) @test.name))) @test.declaration
(preproc_include path: [(system_lib_string) (string_literal)] @reference.import)
(using_declaration [(identifier) (qualified_identifier)] @reference.import)
(import_declaration name: (_) @reference.import)
(call_expression function: (identifier) @reference.call)
(call_expression function: (field_expression argument: (_) @reference.container field: (field_identifier) @reference.call))
(call_expression function: (qualified_identifier scope: (_) @reference.container name: (_) @reference.call))
(identifier) @reference.identifier
(field_identifier) @reference.identifier
(type_identifier) @reference.identifier
