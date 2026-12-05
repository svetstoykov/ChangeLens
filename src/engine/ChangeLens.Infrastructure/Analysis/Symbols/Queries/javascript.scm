(class_declaration name: (identifier) @symbol.name) @symbol.type
(function_declaration name: (identifier) @symbol.name) @symbol.function
(method_definition name: (property_identifier) @symbol.name) @symbol.method
(field_definition property: (property_identifier) @symbol.name) @symbol.field
(lexical_declaration (variable_declarator name: (identifier) @symbol.name)) @symbol.field
(call_expression function: (identifier) @test.callee arguments: (arguments . (string (string_fragment) @test.name))) @test.declaration
(import_specifier name: (identifier) @reference.import)
(import_clause (identifier) @reference.import)
(import_statement source: (string (string_fragment) @reference.import_source))
(call_expression function: (identifier) @reference.call)
(call_expression function: (member_expression property: (property_identifier) @reference.call))
(new_expression constructor: (identifier) @reference.call)
(identifier) @reference.identifier
