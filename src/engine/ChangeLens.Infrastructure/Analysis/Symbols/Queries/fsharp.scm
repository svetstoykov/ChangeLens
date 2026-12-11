(namespace name: (long_identifier) @symbol.name) @symbol.module
(named_module name: (long_identifier) @symbol.name) @symbol.module
(module_defn (identifier) @symbol.name) @symbol.module

(type_definition (_ (type_name type_name: (_) @symbol.name))) @symbol.type

(function_or_value_defn (function_declaration_left (identifier) @symbol.name)) @symbol.function
(function_or_value_defn
  (value_declaration_left (identifier_pattern (long_identifier_or_op) @symbol.name))) @symbol.field
(member_defn
  (method_or_prop_defn name: (property_or_ident [(identifier) (op_identifier)] @symbol.name .))) @symbol.method
(member_defn (property_or_ident [(identifier) (op_identifier)] @symbol.name .)) @symbol.property
(member_defn (member_signature (identifier) @symbol.name)) @symbol.method

(_
  (attributes (attribute) @test.attribute)
  (function_or_value_defn
    [(function_declaration_left (identifier) @test.name)
     (value_declaration_left (identifier_pattern (long_identifier_or_op) @test.name))])) @test.declaration
(member_defn
  (attributes (attribute) @test.attribute)
  (method_or_prop_defn name: (property_or_ident [(identifier) (op_identifier)] @test.name .))) @test.declaration

(application_expression
  . (long_identifier_or_op) @test.callee
  . (const [(string) (verbatim_string) (triple_quoted_string)] @test.name)) @test.declaration

(import_decl (long_identifier) @reference.import)
(application_expression . (long_identifier_or_op (identifier) @reference.call))
(application_expression
  . (long_identifier_or_op (long_identifier (identifier) @reference.call .)))
(application_expression
  . (dot_expression field: (long_identifier_or_op (identifier) @reference.call)))
