(class_declaration "class" (type_identifier) @symbol.name) @symbol.type
(class_declaration "interface" (type_identifier) @symbol.name) @symbol.interface
(object_declaration (type_identifier) @symbol.name) @symbol.type
(companion_object (type_identifier) @symbol.name) @symbol.type
(function_declaration (simple_identifier) @symbol.name) @symbol.function
(property_declaration (variable_declaration (simple_identifier) @symbol.name)) @symbol.property
(class_parameter (binding_pattern_kind) (simple_identifier) @symbol.name) @symbol.property

(function_declaration
  (modifiers (annotation [(user_type) @test.attribute (constructor_invocation (user_type) @test.attribute)]))
  (simple_identifier) @test.name) @test.declaration

(call_expression
  . (simple_identifier) @test.callee
  (call_suffix (value_arguments . (value_argument (string_literal) @test.name)))) @test.declaration
(call_expression
  . (string_literal) @test.name
  (call_suffix (annotated_lambda))) @test.declaration

(import_header (identifier) @reference.import)
(call_expression . (simple_identifier) @reference.call)
(call_expression
  . (navigation_expression (navigation_suffix (simple_identifier) @reference.call) .))
(constructor_invocation (user_type (type_identifier) @reference.call .))
