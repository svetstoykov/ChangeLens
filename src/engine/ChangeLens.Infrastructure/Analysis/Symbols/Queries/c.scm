(function_definition declarator: (_) @symbol.declarator) @symbol.function
(declaration declarator: (_) @symbol.declarator) @symbol.function
(struct_specifier name: (type_identifier) @symbol.name) @symbol.type
(union_specifier name: (type_identifier) @symbol.name) @symbol.type
(enum_specifier name: (type_identifier) @symbol.name) @symbol.type
(type_definition declarator: (_) @symbol.declarator) @symbol.type
(field_declaration declarator: (_) @symbol.declarator) @symbol.field
(enumerator name: (identifier) @symbol.name) @symbol.constant
(preproc_function_def name: (identifier) @symbol.name) @symbol.constant
(function_definition type: [(primitive_type) (type_identifier)] @test.callee declarator: (_) @test.name) @test.declaration
(preproc_include path: [(system_lib_string) (string_literal)] @reference.import @reference.import_source)
(call_expression function: (identifier) @reference.call)
(call_expression function: (field_expression field: (field_identifier) @reference.call))
(identifier) @reference.identifier
(field_identifier) @reference.identifier
(type_identifier) @reference.identifier
