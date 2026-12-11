(class_definition name: (identifier) @symbol.name) @symbol.type
(object_definition name: (identifier) @symbol.name) @symbol.type
(trait_definition name: (identifier) @symbol.name) @symbol.type
(enum_definition name: (identifier) @symbol.name) @symbol.type
(simple_enum_case name: (identifier) @symbol.name) @symbol.constant
(package_clause name: (package_identifier) @symbol.name) @symbol.module
(function_definition name: (_) @symbol.name) @symbol.function
(function_declaration name: (_) @symbol.name) @symbol.function
(val_definition pattern: (identifier) @symbol.name) @symbol.field
(val_definition pattern: [(identifiers (identifier) @symbol.name) (tuple_pattern (identifier) @symbol.name)]) @symbol.field
(val_declaration name: (identifier) @symbol.name) @symbol.field
(call_expression function: (identifier) @test.callee
  arguments: (arguments . (string) @test.name)) @test.declaration
(call_expression function: (call_expression function: (identifier) @test.callee
  arguments: (arguments . (string) @test.name))) @test.declaration
(infix_expression left: (string) @test.name operator: (identifier) @test.callee) @test.declaration
(infix_expression left: (infix_expression left: (string) right: (string) @test.name)
  operator: (identifier) @test.callee) @test.declaration
(import_declaration . path: (identifier) @reference.import_source)
(import_declaration path: (identifier) @reference.import)
(import_declaration (namespace_selectors (identifier) @reference.import))
(import_declaration (namespace_selectors (arrow_renamed_identifier name: (identifier) @reference.import)))
(call_expression function: (identifier) @reference.call)
(call_expression function: (field_expression value: (_) @reference.container field: (identifier) @reference.call))
(instance_expression (type_identifier) @reference.call)
(identifier) @reference.identifier
(type_identifier) @reference.identifier
