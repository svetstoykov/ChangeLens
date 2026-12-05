(type_declaration (type_spec name: (type_identifier) @symbol.name)) @symbol.type
(function_declaration name: (identifier) @symbol.name) @symbol.function
(method_declaration name: (field_identifier) @symbol.name) @symbol.method
(field_declaration name: (field_identifier) @symbol.name) @symbol.field
(const_declaration (const_spec name: (identifier) @symbol.name)) @symbol.constant
(function_declaration name: (identifier) @test.name) @test.declaration
(import_spec path: (interpreted_string_literal) @reference.import)
(call_expression function: (identifier) @reference.call)
(call_expression function: (selector_expression field: (field_identifier) @reference.call))
(identifier) @reference.identifier
(type_identifier) @reference.identifier
(field_identifier) @reference.identifier
