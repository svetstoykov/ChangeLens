(class_declaration name: (type_identifier) @symbol.name) @symbol.type
(interface_declaration name: (type_identifier) @symbol.name) @symbol.interface
(type_alias_declaration name: (type_identifier) @symbol.name) @symbol.type
(enum_declaration name: (identifier) @symbol.name) @symbol.type
(function_declaration name: (identifier) @symbol.name) @symbol.function
(method_definition name: (property_identifier) @symbol.name) @symbol.method
(method_signature name: (property_identifier) @symbol.name) @symbol.method
(public_field_definition name: (property_identifier) @symbol.name) @symbol.field
(property_signature name: (property_identifier) @symbol.name) @symbol.property
(lexical_declaration (variable_declarator name: (identifier) @symbol.name)) @symbol.field
(internal_module name: (identifier) @symbol.name) @symbol.module
(call_expression function: (identifier) @test.callee arguments: (arguments . (string (string_fragment) @test.name))) @test.declaration
(import_specifier name: (identifier) @reference.import)
(import_clause (identifier) @reference.import)
(import_statement source: (string (string_fragment) @reference.import_source))
(call_expression function: (identifier) @reference.call)
(call_expression function: (member_expression property: (property_identifier) @reference.call))
(new_expression constructor: (identifier) @reference.call)
(identifier) @reference.identifier
(type_identifier) @reference.identifier
